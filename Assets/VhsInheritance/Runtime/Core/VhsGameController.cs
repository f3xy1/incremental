using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;

namespace VhsInheritance
{
    public sealed partial class VhsGameController : MonoBehaviour
    {
        private enum InteractionKind
        {
            None,
            Pile,
            Shelf,
            Counter,
            UpgradeStand,
            MysteryPerson,
            Television,
            Door
        }

        private enum AssistantState
        {
            Idle,
            ToShelf,
            ToCounter
        }

        [Serializable]
        private sealed class ShelfRuntime
        {
            public CassetteGenre genre;
            public GameObject root;
            public Transform interactionPoint;
            public Transform slotRoot;
            public SpriteRenderer renderer;
            public TextMeshPro label;
            public Rect obstacle;
            public BoxCollider2D footprint;
        }

        [Serializable]
        private sealed class InteractionTarget
        {
            public InteractionKind kind;
            public Transform point;
            public CassetteGenre shelfGenre;
            [NonSerialized] public ShelfRuntime shelf;
        }

        private static readonly Color UiInk = new Color32(48, 39, 53, 255);
        private static readonly Color UiCream = new Color32(48, 39, 53, 255);
        private static readonly Color UiTeal = new Color32(88, 74, 108, 255);
        private static readonly Color UiPink = new Color32(203, 130, 127, 255);
        private static readonly Color UiGold = new Color32(113, 75, 82, 255);
        private static readonly Color UiPurple = new Color32(153, 124, 177, 255);

        [SerializeField] private VhsGameConfig config;

        [Header("Runtime Debug (read only)")]
        [SerializeField] private GamePhase debugPhase;
        [SerializeField] private int debugPileCount;
        [SerializeField] private int debugMachineOverflow;
        [SerializeField] private int debugQueueCount;

        [Header("Scene: shelves and interaction points")]
        [SerializeField] private List<ShelfRuntime> shelves = new List<ShelfRuntime>();
        [SerializeField] private List<InteractionTarget> interactions = new List<InteractionTarget>();
        private readonly List<Rect> navigationObstacles = new List<Rect>();
        [SerializeField] private List<GameObject> visitorVisuals = new List<GameObject>();
        private readonly Queue<KeyValuePair<string, string>> tutorialQueue = new Queue<KeyValuePair<string, string>>();
        [SerializeField] private Rect walkableBounds = new Rect(-9f, -4.8f, 18f, 8.05f);

        private VhsSaveData save;
        private GamePhase phase = GamePhase.MainMenu;
        [Header("Scene: world objects")]
        [SerializeField] private Camera gameCamera;
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Transform worldRoot;
        [SerializeField] private SpriteRenderer salonBackground;
        [SerializeField] private SpriteRenderer salonVignette;
        [SerializeField] private Transform pileVisualRoot;
        [SerializeField] private Transform player;
        [SerializeField] private SpriteRenderer playerRenderer;
        [SerializeField] private SpriteRenderer handCassetteRenderer;
        [SerializeField] private TextMeshPro handWorldLabel;
        [SerializeField] private SpriteRenderer nightTintRenderer;
        [SerializeField] private SpriteRenderer machineRenderer;
        [SerializeField] private Transform pilePoint;
        [SerializeField] private SpriteRenderer interactionHalo;
        [SerializeField] private Transform counterPoint;
        [SerializeField] private Transform upgradePoint;
        [SerializeField] private Transform mysteryPoint;
        [SerializeField] private Transform televisionPoint;
        [SerializeField] private Transform doorPoint;
        [SerializeField] private GameObject mysteryObject;
        [SerializeField] private GameObject visitorBubble;
        private readonly Dictionary<string, VhsPileCassette> pileObjects = new Dictionary<string, VhsPileCassette>();
        [SerializeField] private List<BoxCollider2D> fixtureColliders = new List<BoxCollider2D>();
        [SerializeField] private SortingGroup playerDepthGroup;
        [SerializeField] private SortingGroup assistantDepthGroup;
        [SerializeField] private int[] debugShelfCounts = new int[4];

        [SerializeField] private GameObject assistantObject;
        [SerializeField] private SpriteRenderer assistantRenderer;
        private AssistantState assistantState;
        private float assistantCooldown;
        private CassetteData assistantHeldCassette;
        private string assistantTargetVisitorId;
        private readonly List<Vector2> assistantPath = new List<Vector2>();
        private int assistantPathIndex;
        private ShelfRuntime assistantReservedShelf;
        private int assistantReservedSlot = -1;

        [Header("Scene: HUD and panels")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private TextMeshProUGUI moneyText;
        [SerializeField] private TextMeshProUGUI phaseText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI handsText;
        [SerializeField] private TextMeshProUGUI orderText;
        [SerializeField] private GameObject orderPanelObject;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private GameObject tutorialPanel;
        [SerializeField] private TextMeshProUGUI tutorialText;
        private float tutorialHideAt;
        [SerializeField] private UnityEngine.UI.Button startDayButton;

        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private TextMeshProUGUI upgradeMoneyText;
        [SerializeField] private GameObject resultsPanel;
        [SerializeField] private TextMeshProUGUI resultsText;
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TextMeshProUGUI dialogueText;
        [SerializeField] private GameObject inspectPanel;
        [SerializeField] private UnityEngine.UI.Image inspectCover;
        [SerializeField] private TextMeshProUGUI inspectTitle;
        [SerializeField] private TextMeshProUGUI inspectDescription;
        [SerializeField] private GameObject cutscenePanel;
        [SerializeField] private TextMeshProUGUI cutsceneLoreText;
        [SerializeField] private TextMeshProUGUI cutsceneGlitchText;
        [SerializeField] private UnityEngine.UI.Button cutsceneContinueButton;
        [SerializeField] private GameObject shelfBrowserPanel;
        private ShelfRuntime browsedShelf;
        [SerializeField] private TextMeshProUGUI shelfBrowserTitle;
        [SerializeField] private TextMeshProUGUI shelfBrowserStatus;
        [SerializeField] private List<UnityEngine.UI.Button> shelfSlotButtons = new List<UnityEngine.UI.Button>();
        [SerializeField] private UnityEngine.UI.Image patienceFill;
        [SerializeField] private TextMeshProUGUI patienceText;
        [SerializeField] private TextMeshProUGUI feedbackText;
        private float feedbackUntil;
        [SerializeField] private GameObject topBarObject;
        [SerializeField] private UnityEngine.UI.Image[] inventoryIcons;

        private bool paused;
        private float previousTimeScale = 1f;
        private InteractionTarget nearestInteraction;
        private int lastOverflowLogBucket = -1;
        private Coroutine cutsceneRoutine;

        [Header("Authored scene anchors")]
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform morningSpawn;
        [SerializeField] private Transform eveningSpawn;
        [SerializeField] private Transform machineOutput;
        [SerializeField] private Transform televisionScreen;
        [SerializeField] private float nightZoomSize = 1.25f;
        [SerializeField] private VhsNameDialog saveNameDialog;
        [SerializeField] private VhsUpgradeTree upgradeTree;
        [SerializeField] private List<UiBinding> buttonBindings = new List<UiBinding>();
        private Vector3 cameraHomePosition;
        private Quaternion cameraHomeRotation;
        private float cameraHomeSize;
        private float backdropAspect;
        private Rect playerWalkableBounds;
        private CircleCollider2D playerFeet;

        [Serializable]
        private sealed class UiBinding
        {
            public UnityEngine.UI.Button button;
            public string action;
            public int argument;
        }

        private void RestoreCamera()
        {
            gameCamera.transform.SetPositionAndRotation(cameraHomePosition, cameraHomeRotation);
            gameCamera.orthographicSize = cameraHomeSize;
        }

        private void UpdateBackdrop()
        {
            float aspect = gameCamera.aspect;
            if (Mathf.Approximately(backdropAspect, aspect)) return;

            backdropAspect = aspect;
            FitBackdrop(cameraHomeSize, aspect);
            UpdatePlayerWalkableBounds(aspect);
        }

        private void UpdatePlayerWalkableBounds(float aspect)
        {
            Bounds spriteBounds = playerRenderer.bounds;
            float halfWidth = cameraHomeSize * aspect;
            float bottomOverhang = player.position.y - spriteBounds.min.y;

            playerWalkableBounds = walkableBounds;
            playerWalkableBounds.xMin = Mathf.Min(walkableBounds.xMin, cameraHomePosition.x - halfWidth + spriteBounds.extents.x);
            playerWalkableBounds.xMax = Mathf.Max(walkableBounds.xMax, cameraHomePosition.x + halfWidth - spriteBounds.extents.x);
            playerWalkableBounds.yMin = Mathf.Min(walkableBounds.yMin, cameraHomePosition.y - cameraHomeSize + bottomOverhang);

            if (save != null) player.position = KeepPlayerInsideFloor(player.position);
        }

        private Vector2 KeepPlayerInsideFloor(Vector2 point)
        {
            Vector2 inside = new Vector2(
                Mathf.Clamp(point.x, playerWalkableBounds.xMin, playerWalkableBounds.xMax),
                Mathf.Clamp(point.y, playerWalkableBounds.yMin, playerWalkableBounds.yMax));
            return point == inside || CanPlayerStand(inside) ? inside : (Vector2)playerSpawn.position;
        }

        private void FitBackdrop(float orthographicSize, float viewportAspect = 0f)
        {
            if (salonBackground == null || salonBackground.sprite == null) return;

            float viewportHeight = orthographicSize * 2f;
            Vector2 size = salonBackground.sprite.bounds.size;
            size *= Mathf.Max(1f, viewportHeight / size.y);
            size.x = Mathf.Max(size.x, viewportHeight * viewportAspect);

            SetBackdropLayerSize(salonBackground, size);
            SetBackdropLayerSize(salonVignette, size);
            SetBackdropLayerSize(nightTintRenderer, size);
        }

        private static void SetBackdropLayerSize(SpriteRenderer renderer, Vector2 size)
        {
            if (renderer == null || renderer.sprite == null) return;

            Vector2 spriteSize = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, renderer.transform.localScale.z);
        }

        private void InvokeUi(UiBinding binding)
        {
            switch (binding.action)
            {
                case "StartDay": StartDay(); break;
                case "Pause": TogglePause(); break;
                case "Save": SaveNow(true); binding.button.GetComponentInChildren<TextMeshProUGUI>().text = "Сохранено"; break;
                case "SaveAs": saveNameDialog.Open("Сохранить в новый слот", "Копия салона", name =>
                    { SaveNow(false); VhsSaveSystem.CreateSlot(name, save); Notify("Создан новый слот сохранения"); }); break;
                case "Menu": ReturnToMainMenu(); break;
                case "Upgrade": PurchaseUpgrade((UpgradeType)binding.argument); break;
                case "CloseUpgrades": upgradePanel.SetActive(false); break;
                case "TakeSlot": TakeShelfSlot(binding.argument); break;
                case "CloseShelf": shelfBrowserPanel.SetActive(false); break;
                case "Evening": ProceedToEvening(); break;
                case "ForeignTape": ReceiveForeignCassette(); break;
                case "FinishNight": FinishNightCutscene(); break;
            }
        }

        public VhsGameConfig Config
        {
            get => config;
            set => config = value;
        }

        public GamePhase CurrentPhase => phase;
        public VhsSaveData CurrentSave => save;

        private void Awake()
        {
            if (config == null)
            {
                config = Resources.Load<VhsGameConfig>("VhsGameConfig");
            }

            if (config == null)
            {
                config = ScriptableObject.CreateInstance<VhsGameConfig>();
                config.ResetToPrototypeDefaults();
                Debug.LogWarning("[VHS] Баланс-конфиг не найден. Используются временные значения в памяти.");
            }
            else if (config.upgrades == null || config.upgrades.Count < 10)
            {
                config.ResetToPrototypeDefaults();
            }

            Application.targetFrameRate = 60;
            if (worldRoot == null || canvas == null || gameCamera == null)
            {
                Debug.LogError("[VHS] Сцена салона не настроена: назначьте объекты в Inspector.");
                enabled = false;
                return;
            }
            cameraHomePosition = gameCamera.transform.position;
            cameraHomeRotation = gameCamera.transform.rotation;
            cameraHomeSize = gameCamera.orthographicSize;
            UpdateBackdrop();
            playerFeet = player.GetComponent<CircleCollider2D>();
            foreach (var collider in fixtureColliders)
            {
                var group = collider.GetComponent<SortingGroup>();
                if (group != null) group.sortingOrder = 100 - Mathf.RoundToInt(collider.transform.position.y * 10);
            }
            foreach (var target in interactions)
                if (target.kind == InteractionKind.Shelf) target.shelf = shelves.Find(x => x.genre == target.shelfGenre);
            if (upgradeTree != null) upgradeTree.Initialize(this);
            foreach (var binding in buttonBindings)
            {
                var captured = binding;
                captured.button.onClick.AddListener(() => InvokeUi(captured));
            }
            if (VhsSceneFlow.TakeNewGameRequest(out string name)) NewGame(name);
            else if (!string.IsNullOrEmpty(VhsSaveSystem.ActiveSlotId)) ContinueGame();
            else NewGame();
        }

        private void OnApplicationQuit()
        {
            if (save != null && phase != GamePhase.MainMenu)
            {
                SaveNow(false);
            }
        }

        private void Update()
        {
            UpdateBackdrop();
            UpdateTutorialToast();
            PulseMachine();

            if (phase == GamePhase.MainMenu)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleEscape();
            }

            bool closedUpgradeThisFrame = HandleUpgradeToggleInput();
            if (paused)
            {
                SetHoveredCassette(null);
                UpdateHud();
                return;
            }
            feedbackText.gameObject.SetActive(Time.unscaledTime < feedbackUntil);

            if (phase == GamePhase.EveningPrep && save != null && save.foreignCassetteReceivedToday &&
                Vector2.Distance(player.position, televisionPoint.position) <= 1.35f && !IsBlockingPanelOpen())
            {
                BeginNight();
            }

            HandleInspectInput();
            bool movementBlocked = IsBlockingPanelOpen() || inspectPanel.activeSelf || phase == GamePhase.DayResults || phase == GamePhase.NightCutscene;
            if (!movementBlocked)
            {
                MovePlayer(Time.deltaTime);
                FindNearestInteraction();
                UpdateHoveredCassette();
                UpdateInteractionPrompt();
                if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
                    DropHeldCassette();
                if (!closedUpgradeThisFrame && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    if (hoveredCassette != null) TakeFromPile();
                    else if (nearestInteraction != null && nearestInteraction.kind == InteractionKind.Shelf &&
                        (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
                        OpenShelfBrowser(nearestInteraction.shelf);
                    else Interact();
                }
            }
            else if (!inspectPanel.activeSelf)
            {
                SetHoveredCassette(null);
                promptText.text = string.Empty;
            }
            else SetHoveredCassette(null);

            switch (phase)
            {
                case GamePhase.DayPlay:
                    UpdateDay(Time.deltaTime);
                    break;
                case GamePhase.MorningPrep:
                    SetAtmosphere(0f);
                    break;
                case GamePhase.EveningPrep:
                    SetAtmosphere(0.38f);
                    break;
                case GamePhase.NightPlay:
                case GamePhase.NightCutscene:
                    SetAtmosphere(0.62f);
                    break;
            }

            UpdatePlayerDepth();
            UpdateHud();
            UpdateDebugFields();

#if UNITY_EDITOR
            if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
            {
                DebugAdvancePhase();
            }
            if (Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame && save != null)
            {
                save.totalMoney += 100;
                UpdateHud();
                RefreshUpgradeMenu();
            }
#endif
        }

        private static readonly Color UiSurface = new Color32(221, 204, 231, 255);
        private static readonly Color UiPaper = new Color32(255, 242, 204, 255);
        private static readonly Color UiMuted = new Color32(109, 92, 115, 255);

        private void OpenShelfBrowser(ShelfRuntime shelf)
        {
            if (phase != GamePhase.DayPlay || shelf == null || !ShelfUnlocked(shelf.genre)) return;
            browsedShelf = shelf;
            RefreshShelfBrowser();
            shelfBrowserPanel.SetActive(true);
            interactionHalo.gameObject.SetActive(false);
        }

        private void RefreshShelfBrowser()
        {
            if (browsedShelf == null) return;
            ShelfData data = GetShelfData(browsedShelf.genre);
            shelfBrowserTitle.text = "Полка · " + VhsNames.Genre(browsedShelf.genre);
            shelfBrowserStatus.text = $"В руках {save.hands.Count}/{CarryCapacity()}  ·  Забирайте кассеты в нужном порядке";
            for (int i = 0; i < shelfSlotButtons.Count; i++)
            {
                var button = shelfSlotButtons[i];
                bool visible = i < data.slots.Count;
                button.gameObject.SetActive(visible);
                if (!visible) continue;
                ShelfSlotData slot = data.slots[i];
                bool occupied = slot.occupied && slot.cassette != null;
                button.interactable = occupied && save.hands.Count < CarryCapacity();
                var image = button.GetComponent<UnityEngine.UI.Image>();
                image.color = occupied ? Color.Lerp(UiSurface, VhsSpriteFactory.GenreColor(slot.cassette.genre), 0.3f) : UiSurface;
                button.GetComponentInChildren<TextMeshProUGUI>().text = occupied
                    ? $"{(slot.cassette.isMisplaced ? "! " : "")}{VhsNames.Genre(slot.cassette.genre)}" : "—";
            }
        }

        private void TakeShelfSlot(int index)
        {
            if (phase != GamePhase.DayPlay || browsedShelf == null || save.hands.Count >= CarryCapacity()) return;
            ShelfData data = GetShelfData(browsedShelf.genre);
            if (index < 0 || index >= data.slots.Count) return;
            ShelfSlotData slot = data.slots[index];
            if (!slot.occupied || slot.cassette == null) return;
            save.hands.Add(slot.cassette);
            slot.occupied = false;
            slot.cassette = null;
            RefreshHandsVisual();
            RefreshShelfVisual(browsedShelf);
            RefreshShelfBrowser();
            if (save.hands.Count >= CarryCapacity()) shelfBrowserPanel.SetActive(false);
        }

        private void Notify(string message, bool success = true)
        {
            feedbackText.text = message;
            feedbackText.color = success ? UiGold : UiPink;
            feedbackUntil = Time.unscaledTime + 3f;
            feedbackText.gameObject.SetActive(true);
        }

        public void NewGame() => NewGame("Новый салон");

        public void NewGame(string name)
        {
            save = CreateNewSave();
            VhsSaveSystem.CreateSlot(name, save);
            EnterLoadedGame();
            SaveNow(false);
        }

        public void ContinueGame()
        {
            VhsSaveData loaded = VhsSaveSystem.Load();
            if (loaded == null)
            {
                VhsSceneFlow.OpenMenu();
                return;
            }

            save = loaded;
            ValidateSaveData();
            EnterLoadedGame();
        }

        private VhsSaveData CreateNewSave()
        {
            VhsSaveData data = new VhsSaveData
            {
                totalMoney = 0,
                currentDayIndex = 1,
                phase = GamePhase.MorningPrep,
                dayTimeRemaining = config.dayDurationSeconds,
                machineTimer = config.machineStartIntervalSeconds,
                visitorSpawnTimer = config.baseVisitorSpawnInterval,
                playerX = playerSpawn.position.x,
                playerY = playerSpawn.position.y
            };
            save = data;
            EnsureShelfData();
            List<CassetteGenre> genres = UnlockedGenres();
            for (int i = 0; i < config.initialPileCount; i++)
            {
                data.pile.Add(CreateCassette(genres[UnityEngine.Random.Range(0, genres.Count)]));
            }

            return data;
        }

        private void ValidateSaveData()
        {
            if (save.upgradeLevels == null || save.upgradeLevels.Length != 10)
            {
                int[] migrated = new int[10];
                if (save.upgradeLevels != null)
                {
                    Array.Copy(save.upgradeLevels, migrated, Mathf.Min(save.upgradeLevels.Length, migrated.Length));
                }
                save.upgradeLevels = migrated;
            }
            save.shelves ??= new List<ShelfData>();
            save.pile ??= new List<CassetteData>();
            save.machineStoredCassettes ??= new List<CassetteData>();
            save.hands ??= new List<CassetteData>();
            save.floorCassettes ??= new List<FloorCassetteData>();
            // JsonUtility materializes null inline classes as empty objects. They are not tapes.
            if (save.assistantHeldCassette != null && string.IsNullOrEmpty(save.assistantHeldCassette.id))
                save.assistantHeldCassette = null;
            save.pile.RemoveAll(tape => tape == null || string.IsNullOrEmpty(tape.id));
            save.machineStoredCassettes.RemoveAll(tape => tape == null || string.IsNullOrEmpty(tape.id));
            save.hands.RemoveAll(tape => tape == null || string.IsNullOrEmpty(tape.id));
            save.floorCassettes.RemoveAll(tape => tape == null || tape.cassette == null || string.IsNullOrEmpty(tape.cassette.id));
            save.visitors ??= new List<VisitorData>();
            save.dayStats ??= new DayStatsData();
            save.tutorialFlagsShown ??= new List<string>();
            save.currentDayIndex = Mathf.Max(1, save.currentDayIndex);
            if (save.phase == GamePhase.MainMenu || save.phase == GamePhase.NightCutscene)
            {
                save.phase = save.phase == GamePhase.NightCutscene ? GamePhase.NightPlay : GamePhase.MorningPrep;
            }
            EnsureShelfData();
        }

        private void EnterLoadedGame()
        {
            ValidateSaveData();
            paused = false;
            tutorialQueue.Clear();
            tutorialPanel.SetActive(false);
            inspectPanel.SetActive(false);
            saveNameDialog.Close();
            pausePanel.SetActive(false);
            upgradePanel.SetActive(false);
            shelfBrowserPanel.SetActive(false);
            if (save.assistantHeldCassette != null)
            {
                ReturnCassetteToPile(save.assistantHeldCassette);
                save.assistantHeldCassette = null;
            }
            assistantHeldCassette = null;
            assistantState = AssistantState.Idle;
            Time.timeScale = 1f;
            RestoreCamera();
            hudRoot.SetActive(true);
            player.position = KeepPlayerInsideFloor(new Vector2(save.playerX, save.playerY));
            SetPhase(save.phase, false);
            RefreshAllShelfVisuals();
            RefreshPileVisual();
            RefreshFloorVisual();
            RefreshHandsVisual();
            UpdateVisitorVisuals();
            UpdateHud();
        }

        private void SetPhase(GamePhase newPhase, bool persist = true)
        {
            phase = newPhase;
            debugPhase = newPhase;
            if (save != null && persist && newPhase != GamePhase.MainMenu)
            {
                save.phase = newPhase;
            }

            startDayButton.gameObject.SetActive(newPhase == GamePhase.MorningPrep);
            resultsPanel.SetActive(newPhase == GamePhase.DayResults);
            dialoguePanel.SetActive(false);
            cutscenePanel.SetActive(newPhase == GamePhase.NightCutscene);
            mysteryObject.SetActive(newPhase == GamePhase.EveningPrep && save != null && !save.foreignCassetteReceivedToday);
            assistantObject.SetActive(newPhase == GamePhase.DayPlay && IsUpgradeUnlocked(UpgradeType.CounterAssistant));

            if (newPhase == GamePhase.DayResults)
            {
                UpdateResultsText();
            }
            if (newPhase != GamePhase.DayPlay) shelfBrowserPanel.SetActive(false);
            interactionHalo.gameObject.SetActive(false);
            if (newPhase == GamePhase.MorningPrep)
            {
                promptText.text = "Перед сменой можно купить улучшения у стойки";
            }
            if (newPhase == GamePhase.NightPlay)
            {
                ShowTutorialOnce("night_tv", "Подойди к телевизору и посмотри запись");
            }

            RefreshShelfAvailability();
            UpdateHud();
        }

        public void StartDay()
        {
            if (save == null || phase != GamePhase.MorningPrep)
            {
                return;
            }

            upgradePanel.SetActive(false);
            save.dayStats.Reset();
            save.dayTimeRemaining = config.dayDurationSeconds;
            save.visitors.Clear();
            save.hands.Clear();
            save.visitorSpawnTimer = VisitorSpawnInterval();
            save.foreignCassetteReceivedToday = false;
            save.foreignCassetteWatchedToday = false;
            AddVisitor();
            assistantCooldown = config.GetAssistantStats(UpgradeLevel(UpgradeType.CounterAssistant)).deliveryCooldown;
            assistantState = AssistantState.Idle;
            assistantHeldCassette = null;
            save.assistantHeldCassette = null;
            SetPhase(GamePhase.DayPlay);
            ShowTutorialOnce("day_wasd", "WASD — ходьба");
            RefreshHandsVisual();
            UpdateVisitorVisuals();
        }

        private void EndDay()
        {
            if (phase != GamePhase.DayPlay)
            {
                return;
            }

            if (save.visitors.Count > 0)
            {
                save.dayStats.failedOrders += save.visitors.Count;
                save.visitors.Clear();
            }

            ReturnHandsToPile();
            if (assistantHeldCassette != null) ReturnCassetteToPile(assistantHeldCassette);
            assistantHeldCassette = null;
            save.assistantHeldCassette = null;
            assistantReservedShelf = null;
            assistantState = AssistantState.Idle;
            inspectPanel.SetActive(false);
            shelfBrowserPanel.SetActive(false);
            save.foreignCassetteReceivedToday = false;
            save.foreignCassetteWatchedToday = false;
            SetPhase(GamePhase.DayResults);
            UpdateVisitorVisuals();
            ShowTutorialOnce("results_upgrades", "Трать деньги на улучшения у стойки перед началом дня");
            SaveNow(false);
        }

        private void ProceedToEvening()
        {
            if (phase != GamePhase.DayResults)
            {
                return;
            }

            resultsPanel.SetActive(false);
            player.position = eveningSpawn.position;
            save.playerX = player.position.x;
            save.playerY = player.position.y;
            SetPhase(GamePhase.EveningPrep);
        }

        private void OpenMysteryDialogue()
        {
            if (phase != GamePhase.EveningPrep || save.foreignCassetteReceivedToday)
            {
                return;
            }

            dialogueText.text = "НЕЗНАКОМЕЦ:\n«Эту запись не сдавали в ваш салон. Но она всё равно знает дорогу домой. Посмотрите её сегодня — и не перематывайте.»";
            dialoguePanel.SetActive(true);
        }

        private void ReceiveForeignCassette()
        {
            if (save == null || phase != GamePhase.EveningPrep || save.foreignCassetteReceivedToday)
            {
                dialoguePanel.SetActive(false);
                return;
            }

            save.foreignCassetteReceivedToday = true;
            CassetteData foreign = CreateCassette(CassetteGenre.Action);
            foreign.isForeign = true;
            save.hands.Add(foreign);
            RefreshHandsVisual();
            dialoguePanel.SetActive(false);
            mysteryObject.SetActive(false);
            promptText.text = "Чужая кассета получена. Идите к телевизору.";
            SaveNow(false);
        }

        private void BeginNight()
        {
            if (phase != GamePhase.EveningPrep || !save.foreignCassetteReceivedToday)
            {
                return;
            }

            SetPhase(GamePhase.NightPlay);
        }

        private void InteractWithTelevision()
        {
            if (phase != GamePhase.NightPlay)
            {
                return;
            }
            if (save.foreignCassetteWatchedToday)
            {
                promptText.text = "Запись уже просмотрена. Можно уходить через дверь.";
                return;
            }
            if (!save.foreignCassetteReceivedToday)
            {
                promptText.text = "Нечего вставлять в видеомагнитофон.";
                return;
            }

            SetPhase(GamePhase.NightCutscene);
            cutscenePanel.SetActive(false);
            cutsceneContinueButton.gameObject.SetActive(false);
            if (cutsceneRoutine != null)
            {
                StopCoroutine(cutsceneRoutine);
            }
            cutsceneRoutine = StartCoroutine(PlayNightCutscene());
        }

        private IEnumerator PlayNightCutscene()
        {
            Vector3 initialPosition = gameCamera.transform.position;
            float initialSize = gameCamera.orthographicSize;
            float zoomStarted = Time.unscaledTime;
            while (Time.unscaledTime - zoomStarted < 0.75f)
            {
                float t = Mathf.SmoothStep(0, 1, (Time.unscaledTime - zoomStarted) / 0.75f);
                gameCamera.transform.position = Vector3.Lerp(initialPosition, new Vector3(televisionScreen.position.x, televisionScreen.position.y, cameraHomePosition.z), t);
                gameCamera.orthographicSize = Mathf.Lerp(initialSize, nightZoomSize, t);
                yield return null;
            }
            cutscenePanel.SetActive(true);
            string lore = config.loreFragments != null && config.loreFragments.Length > 0
                ? save.currentDayIndex <= config.loreFragments.Length ? config.loreFragments[save.currentDayIndex - 1]
                    : string.Format(config.loreAfterLastFragment, save.currentDayIndex)
                : "На экране — пустой салон. В глубине кто-то ставит кассету на полку.";
            cutsceneLoreText.text = string.Empty;
            float started = Time.unscaledTime;
            int characters = 0;
            while (characters < lore.Length)
            {
                characters = Mathf.Min(lore.Length, characters + 2);
                cutsceneLoreText.text = lore.Substring(0, characters);
                cutsceneGlitchText.text = UnityEngine.Random.value < 0.16f ? "///  ---  ///\nTRACKING" : string.Empty;
                yield return new WaitForSecondsRealtime(0.035f);
            }

            while (Time.unscaledTime - started < 3f)
            {
                yield return null;
            }
            cutsceneGlitchText.text = string.Empty;
            cutsceneContinueButton.gameObject.SetActive(true);
        }

        private void FinishNightCutscene()
        {
            if (phase != GamePhase.NightCutscene)
            {
                return;
            }

            if (cutsceneRoutine != null)
            {
                StopCoroutine(cutsceneRoutine);
                cutsceneRoutine = null;
            }
            RestoreCamera();
            save.foreignCassetteWatchedToday = true;
            save.hands.RemoveAll(cassette => cassette.isForeign);
            RefreshHandsVisual();
            cutscenePanel.SetActive(false);
            SetPhase(GamePhase.NightPlay);
            SaveNow(false);
        }

        private void InteractWithDoor()
        {
            if (phase != GamePhase.NightPlay)
            {
                return;
            }

            if (!save.foreignCassetteWatchedToday)
            {
                promptText.text = "Сначала посмотрите чужую кассету.";
                return;
            }

            save.currentDayIndex++;
            save.foreignCassetteReceivedToday = false;
            save.foreignCassetteWatchedToday = false;
            save.visitors.Clear();
            save.hands.Clear();
            player.position = morningSpawn.position;
            save.playerX = player.position.x;
            save.playerY = player.position.y;
            SetPhase(GamePhase.MorningPrep);
            RefreshHandsVisual();
            SaveNow(false);
        }

        private void UpdateDay(float deltaTime)
        {
            save.dayTimeRemaining -= deltaTime;
            if (save.dayTimeRemaining <= 0f)
            {
                save.dayTimeRemaining = 0f;
                EndDay();
                return;
            }

            UpdateMachine(deltaTime);
            UpdateVisitors(deltaTime);
            UpdateAssistant(deltaTime);
            float dusk = config.duskFadeDurationSeconds <= 0f ? 0f : Mathf.Clamp01((config.duskFadeDurationSeconds - save.dayTimeRemaining) / config.duskFadeDurationSeconds);
            SetAtmosphere(dusk * 0.48f);
        }

        private void UpdateMachine(float deltaTime)
        {
            save.machineTimer -= deltaTime;
            float interval = MachineInterval();
            while (save.machineTimer <= 0f)
            {
                ProduceCassette();
                save.machineTimer += interval;
            }

            if ((save.machineOverflow > 0 || save.machineStoredCassettes.Count > 0) && save.pile.Count < PileCapacity())
            {
                save.overflowDrainTimer -= deltaTime;
                if (save.overflowDrainTimer <= 0f)
                {
                    save.overflowDrainTimer = config.overflowDrainIntervalSeconds;
                    if (save.machineStoredCassettes.Count > 0)
                    {
                        save.pile.Add(save.machineStoredCassettes[0]);
                        save.machineStoredCassettes.RemoveAt(0);
                    }
                    else
                    {
                        List<CassetteGenre> genres = UnlockedGenres();
                        save.pile.Add(CreateCassette(genres[UnityEngine.Random.Range(0, genres.Count)]));
                        save.machineOverflow--;
                    }
                    RefreshPileVisual();
                }
            }
        }

        private void ProduceCassette()
        {
            if (save.pile.Count < PileCapacity())
            {
                List<CassetteGenre> genres = UnlockedGenres();
                save.pile.Add(CreateCassette(genres[UnityEngine.Random.Range(0, genres.Count)]));
                RefreshPileVisual();
            }
            else
            {
                save.machineOverflow++;
                int bucket = save.machineOverflow / 10;
                if (save.machineOverflow == 1 || bucket != lastOverflowLogBucket)
                {
                    lastOverflowLogBucket = bucket;
                    Debug.Log($"[VHS DEBUG] Куча заполнена. В аппарате накоплено: {save.machineOverflow}");
                }
            }
        }

        private void UpdateVisitors(float deltaTime)
        {
            save.visitorSpawnTimer -= deltaTime;
            if (save.visitorSpawnTimer <= 0f && save.visitors.Count < config.maxVisibleVisitors)
            {
                AddVisitor();
                save.visitorSpawnTimer = VisitorSpawnInterval();
            }

            bool changed = false;
            for (int i = save.visitors.Count - 1; i >= 0; i--)
            {
                save.visitors[i].patienceRemaining -= deltaTime;
                if (save.visitors[i].patienceRemaining <= 0f)
                {
                    FailVisitor(i, "Посетитель не дождался", true);
                    changed = true;
                }
            }

            if (changed)
            {
                UpdateVisitorVisuals();
            }
        }

        private void AddVisitor()
        {
            if (save.visitors.Count >= config.maxVisibleVisitors)
            {
                return;
            }

            int dayIndex = Mathf.Clamp(save.currentDayIndex - 1, 0, Mathf.Max(0, (config.orderMaximumByDay?.Length ?? 0) - 1));
            int maximum = config.orderMaximumByDay != null && config.orderMaximumByDay.Length > 0 ? config.orderMaximumByDay[dayIndex] : 3;
            int size = UnityEngine.Random.Range(1, Mathf.Max(2, maximum + 1));
            List<CassetteGenre> genres = UnlockedGenres();
            VisitorData visitor = new VisitorData
            {
                id = Guid.NewGuid().ToString("N"),
                patienceRemaining = VisitorPatience(),
                hasReadOrder = false,
                visualVariant = UnityEngine.Random.Range(0, 6)
            };
            for (int i = 0; i < size; i++)
            {
                int genreIndex = (int)genres[UnityEngine.Random.Range(0, genres.Count)];
                visitor.totalByGenre[genreIndex]++;
                visitor.remainingByGenre[genreIndex]++;
            }
            save.visitors.Add(visitor);
            UpdateVisitorVisuals();
        }

        private void FailVisitor(int index, string reason, bool countFailure)
        {
            if (index < 0 || index >= save.visitors.Count)
            {
                return;
            }
            if (countFailure)
            {
                save.dayStats.failedOrders++;
            }
            bool wasActive = index == 0;
            save.visitors.RemoveAt(index);
            if (wasActive)
            {
                promptText.text = reason;
                Notify(reason, false);
            }
            UpdateVisitorVisuals();
        }

        private void CompleteActiveVisitor()
        {
            if (save.visitors.Count == 0)
            {
                return;
            }

            VisitorData visitor = save.visitors[0];
            int payout = Mathf.RoundToInt(config.baseOrderPayout * visitor.TotalCount() *
                (1f + config.uniqueGenrePayoutBonus * visitor.UniqueGenreCount()) * OrderPayoutMultiplier());
            save.totalMoney += payout;
            save.dayStats.moneyEarned += payout;
            save.dayStats.completedOrders++;
            save.visitors.RemoveAt(0);
            promptText.text = $"Заказ выполнен: +${payout}";
            Notify($"Заказ выполнен  +${payout}");
            UpdateVisitorVisuals();
        }

        private void DeliverCassette(CassetteData cassette, string expectedVisitorId, bool fromAssistant = false)
        {
            if (cassette == null || save.visitors.Count == 0)
            {
                ReturnCassetteToPile(cassette);
                return;
            }

            VisitorData active = save.visitors[0];
            if (!string.IsNullOrEmpty(expectedVisitorId) && active.id != expectedVisitorId)
            {
                ReturnCassetteToPile(cassette);
                return;
            }

            int genreIndex = (int)cassette.genre;
            if (fromAssistant && (genreIndex < 0 || genreIndex >= active.remainingByGenre.Length || active.remainingByGenre[genreIndex] <= 0))
            {
                ReturnCassetteToPile(cassette);
                return;
            }
            if (cassette.isForeign || genreIndex < 0 || genreIndex >= active.remainingByGenre.Length || active.remainingByGenre[genreIndex] <= 0)
            {
                FailVisitor(0, "Неверная кассета — заказ провален", true);
                return;
            }

            active.remainingByGenre[genreIndex]--;
            if (active.RemainingCount() <= 0)
            {
                CompleteActiveVisitor();
            }
            else
            {
                promptText.text = "Кассета принята. Нужны остальные позиции.";
            }
        }

        private void UpdateVisitorVisuals()
        {
            int count = save != null ? save.visitors.Count : 0;
            for (int i = 0; i < visitorVisuals.Count; i++)
            {
                GameObject visual = visitorVisuals[i];
                bool active = i < count;
                visual.SetActive(active);
                if (!active)
                {
                    continue;
                }

                visual.transform.localPosition = Vector3.zero;
                visual.GetComponent<SpriteRenderer>().sprite = VhsSpriteFactory.Visitor(save.visitors[i].visualVariant);
            }

            bool showBubble = count > 0 && phase == GamePhase.DayPlay && !save.visitors[0].hasReadOrder &&
                Vector2.Distance(player != null ? player.position : Vector3.zero, counterPoint.position) < 2.4f;
            visitorBubble.SetActive(showBubble);
            if (showBubble)
            {
                // Bubble position is authored relative to the queue.
            }
        }

        private void TakeFromPile()
        {
            TakeHoveredCassette();
        }

        private void InteractWithShelf(ShelfRuntime shelf)
        {
            if (shelf == null || !ShelfUnlocked(shelf.genre))
            {
                return;
            }
            ShelfData data = GetShelfData(shelf.genre);
            if (save.hands.Count > 0)
            {
                int slotIndex = FirstEmptySlot(data);
                if (slotIndex < 0)
                {
                    promptText.text = "На полке нет свободных слотов.";
                    return;
                }
                CassetteData cassette = save.hands[0];
                save.hands.RemoveAt(0);
                bool correct = cassette.genre == shelf.genre && !cassette.isForeign;
                cassette.isMisplaced = !correct;
                data.slots[slotIndex].occupied = true;
                data.slots[slotIndex].cassette = cassette;
                if (correct)
                {
                    save.dayStats.correctlyShelved++;
                    if (!cassette.placementRewardClaimed)
                    {
                        cassette.placementRewardClaimed = true;
                        save.totalMoney += config.correctShelfReward;
                        save.dayStats.moneyEarned += config.correctShelfReward;
                        promptText.text = $"Верно: +${config.correctShelfReward}";
                        Notify($"Верный жанр  +${config.correctShelfReward}");
                    }
                    else
                    {
                        promptText.text = "Кассета возвращена на правильную полку.";
                    }
                }
                else
                {
                    save.dayStats.misplacedShelved++;
                    promptText.text = "Жанр не совпал. Кассета осталась на полке.";
                    Notify("Не тот жанр. Кассету можно забрать обратно.", false);
                }
                RefreshHandsVisual();
                RefreshShelfVisual(shelf);
            }
            else
            {
                OpenShelfBrowser(shelf);
            }
        }

        private void InteractWithCounter()
        {
            if (save.visitors.Count == 0)
            {
                promptText.text = "У прилавка никого нет.";
                return;
            }
            VisitorData active = save.visitors[0];
            if (!active.hasReadOrder)
            {
                active.hasReadOrder = true;
                UpdateVisitorVisuals();
                ShowTutorialOnce("day_delivery", "Принеси все кассеты из списка и отдай посетителю (E)");
                promptText.text = "Список заказа добавлен в HUD.";
                return;
            }
            if (save.hands.Count == 0)
            {
                promptText.text = "Возьмите нужные кассеты с полок.";
                return;
            }

            CassetteData cassette = save.hands[0];
            save.hands.RemoveAt(0);
            DeliverCassette(cassette, active.id);
            RefreshHandsVisual();
        }

        private void ReturnHandsToPile()
        {
            while (save.hands.Count > 0)
            {
                CassetteData cassette = save.hands[0];
                save.hands.RemoveAt(0);
                ReturnCassetteToPile(cassette);
            }
            RefreshHandsVisual();
            RefreshPileVisual();
        }

        private void ReturnCassetteToPile(CassetteData cassette)
        {
            if (cassette == null || cassette.isForeign)
            {
                return;
            }
            cassette.isMisplaced = false;
            if (save.pile.Count < PileCapacity())
            {
                save.pile.Add(cassette);
            }
            else
            {
                save.machineStoredCassettes.Add(cassette);
            }
        }

        private void UpdateAssistant(float deltaTime)
        {
            int level = UpgradeLevel(UpgradeType.CounterAssistant);
            bool unlocked = level > 0;
            assistantObject.SetActive(unlocked && phase == GamePhase.DayPlay);
            if (!unlocked)
            {
                return;
            }

            if (assistantState == AssistantState.Idle)
            {
                assistantCooldown -= deltaTime;
                if (assistantCooldown <= 0f)
                {
                    TryStartAssistantDelivery();
                }
                return;
            }

            AssistantStats stats = config.GetAssistantStats(level);
            if (MoveAssistantAlongPath(deltaTime, stats.moveSpeed))
            {
                if (assistantState == AssistantState.ToShelf)
                {
                    ShelfData data = assistantReservedShelf != null ? GetShelfData(assistantReservedShelf.genre) : null;
                    ShelfSlotData slot = data != null && assistantReservedSlot >= 0 && assistantReservedSlot < data.slots.Count
                        ? data.slots[assistantReservedSlot] : null;
                    if (slot == null || !slot.occupied || slot.cassette == null || save.visitors.Count == 0 || save.visitors[0].id != assistantTargetVisitorId)
                    {
                        assistantState = AssistantState.Idle;
                        assistantCooldown = 1f;
                        return;
                    }
                    assistantHeldCassette = slot.cassette;
                    save.assistantHeldCassette = assistantHeldCassette;
                    slot.occupied = false;
                    slot.cassette = null;
                    RefreshShelfVisual(assistantReservedShelf);
                    assistantState = AssistantState.ToCounter;
                    SetAssistantPath(counterPoint.position);
                }
                else if (assistantState == AssistantState.ToCounter)
                {
                    DeliverCassette(assistantHeldCassette, assistantTargetVisitorId, true);
                    assistantHeldCassette = null;
                    save.assistantHeldCassette = null;
                    assistantTargetVisitorId = null;
                    assistantState = AssistantState.Idle;
                    assistantCooldown = stats.deliveryCooldown;
                }
            }

            assistantDepthGroup.sortingOrder = 100 - Mathf.RoundToInt(assistantObject.transform.position.y * 10f);
            assistantRenderer.sortingOrder = 0;
            assistantObject.transform.Find("Shadow").GetComponent<SpriteRenderer>().sortingOrder = -1;
        }

        private void TryStartAssistantDelivery()
        {
            if (save.visitors.Count == 0)
            {
                assistantCooldown = 1f;
                return;
            }
            VisitorData visitor = save.visitors[0];
            visitor.hasReadOrder = true;
            for (int genreIndex = 0; genreIndex < visitor.remainingByGenre.Length; genreIndex++)
            {
                if (visitor.remainingByGenre[genreIndex] <= 0)
                {
                    continue;
                }
                for (int shelfIndex = 0; shelfIndex < shelves.Count; shelfIndex++)
                {
                    ShelfRuntime shelf = shelves[shelfIndex];
                    ShelfData data = GetShelfData(shelf.genre);
                    for (int slotIndex = 0; slotIndex < data.slots.Count; slotIndex++)
                    {
                        ShelfSlotData slot = data.slots[slotIndex];
                        if (!slot.occupied || slot.cassette == null || (int)slot.cassette.genre != genreIndex)
                        {
                            continue;
                        }
                        assistantTargetVisitorId = visitor.id;
                        assistantReservedShelf = shelf;
                        assistantReservedSlot = slotIndex;
                        assistantState = AssistantState.ToShelf;
                        SetAssistantPath(shelf.interactionPoint.position);
                        UpdateVisitorVisuals();
                        return;
                    }
                }
            }
            assistantCooldown = 2f;
        }

        private void SetAssistantPath(Vector2 goal)
        {
            assistantPath.Clear();
            assistantPath.AddRange(VhsGridPathfinder.FindPath(assistantObject.transform.position, goal, walkableBounds,
                config.pathGridCellSize, navigationObstacles));
            assistantPathIndex = assistantPath.Count > 1 ? 1 : 0;
            if (assistantPath.Count == 0)
            {
                if (assistantHeldCassette != null) ReturnCassetteToPile(assistantHeldCassette);
                assistantHeldCassette = null;
                save.assistantHeldCassette = null;
                assistantState = AssistantState.Idle;
                assistantCooldown = 2f;
            }
        }

        private bool MoveAssistantAlongPath(float deltaTime, float moveSpeed)
        {
            if (assistantPath.Count == 0 || assistantPathIndex >= assistantPath.Count)
            {
                return true;
            }
            Vector2 target = assistantPath[assistantPathIndex];
            assistantObject.transform.position = Vector2.MoveTowards(assistantObject.transform.position, target, moveSpeed * deltaTime);
            if (Vector2.Distance(assistantObject.transform.position, target) < 0.04f)
            {
                assistantPathIndex++;
            }
            return assistantPathIndex >= assistantPath.Count;
        }

        private bool HandleUpgradeToggleInput()
        {
            if (!paused && upgradePanel.activeSelf && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                upgradePanel.SetActive(false);
                return true;
            }
            return false;
        }

        private void RebuildNavigationObstacles()
        {
            Physics2D.SyncTransforms();
            navigationObstacles.Clear();
            foreach (BoxCollider2D collider in fixtureColliders)
            {
                if (!collider.enabled || !collider.gameObject.activeInHierarchy) continue;
                Bounds bounds = collider.bounds;
                navigationObstacles.Add(new Rect(bounds.min.x - 0.14f, bounds.min.y - 0.14f,
                    bounds.size.x + 0.28f, bounds.size.y + 0.28f));
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.45f, 0.78f, 0.69f, 0.8f);
            Rect bounds = Application.isPlaying ? playerWalkableBounds : walkableBounds;
            Gizmos.DrawWireCube(bounds.center, new Vector3(bounds.width, bounds.height, 0));
            foreach (var interaction in interactions)
            {
                if (interaction.point == null) continue;
                Gizmos.DrawWireSphere(interaction.point.position, 0.22f);
                UnityEditor.Handles.Label(interaction.point.position, interaction.kind.ToString());
            }
            if (pileVisualRoot != null) Gizmos.DrawWireCube(pileVisualRoot.position, new Vector3(2.4f, 0.65f, 0));
            if (save == null || pilePoint == null) return;
            UnityEditor.Handles.Label(pilePoint.position, $"Pile {save.pile.Count}/{PileCapacity()} · Machine {save.machineOverflow + save.machineStoredCassettes.Count}");
            foreach (ShelfRuntime shelf in shelves)
                if (shelf.root.activeInHierarchy) UnityEditor.Handles.Label(shelf.root.transform.position,
                    $"{VhsNames.Genre(shelf.genre)} {debugShelfCounts[(int)shelf.genre]}/{ShelfCapacity()}");
        }
#endif

        private void MovePlayer(float deltaTime)
        {
            if (Keyboard.current == null)
            {
                return;
            }
            Vector2 input = Vector2.zero;
            if (Keyboard.current.wKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed) input.y -= 1f;
            if (Keyboard.current.aKey.isPressed) input.x -= 1f;
            if (Keyboard.current.dKey.isPressed) input.x += 1f;
            if (input.sqrMagnitude <= 0f)
            {
                return;
            }
            input.Normalize();
            float speed = config.baseWalkSpeed * UpgradeValue(UpgradeType.WalkSpeed);
            Vector2 current = player.position;
            Vector2 delta = input * speed * deltaTime;
            Vector2 candidateX = new Vector2(current.x + delta.x, current.y);
            if (CanPlayerStand(candidateX)) current.x = candidateX.x;
            Vector2 candidateY = new Vector2(current.x, current.y + delta.y);
            if (CanPlayerStand(candidateY)) current.y = candidateY.y;
            player.position = current;
            if (Mathf.Abs(input.x) > 0.05f)
            {
                Vector3 scale = player.localScale;
                scale.x = Mathf.Abs(scale.x) * (input.x < 0f ? -1f : 1f);
                player.localScale = scale;
            }
            save.playerX = current.x;
            save.playerY = current.y;
            UpdateVisitorVisuals();
        }

        private bool CanPlayerStand(Vector2 point)
        {
            if (point.x < playerWalkableBounds.xMin || point.x > playerWalkableBounds.xMax ||
                point.y < playerWalkableBounds.yMin || point.y > playerWalkableBounds.yMax) return false;
            Vector2 scale = player.lossyScale;
            Vector2 offset = playerFeet != null ? playerFeet.offset * scale : new Vector2(0, 0.1f);
            float radius = playerFeet != null ? playerFeet.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)) : 0.23f;
            foreach (Collider2D collider in Physics2D.OverlapCircleAll(point + offset, radius))
            {
                if (!collider.isTrigger && collider.gameObject != player.gameObject) return false;
            }
            return true;
        }

        private void FindNearestInteraction()
        {
            nearestInteraction = null;
            float bestDistance = config.interactionRadius;
            for (int i = 0; i < interactions.Count; i++)
            {
                InteractionTarget target = interactions[i];
                if (!InteractionAvailable(target))
                {
                    continue;
                }
                float distance = Vector2.Distance(player.position, target.point.position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    nearestInteraction = target;
                }
            }

            interactionHalo.gameObject.SetActive(nearestInteraction != null);
            if (nearestInteraction != null) interactionHalo.transform.position = nearestInteraction.point.position;

            if (phase == GamePhase.DayPlay)
            {
                if (Vector2.Distance(player.position, pilePoint.position) <= 1.7f)
                {
                    ShowTutorialOnce("day_pile", "Наведите курсор на кассету рядом и нажмите E. Q — положить кассету на пол.");
                }
                for (int i = 0; i < shelves.Count; i++)
                {
                    if (ShelfUnlocked(shelves[i].genre) && Vector2.Distance(player.position, shelves[i].interactionPoint.position) <= 1.6f)
                    {
                        ShowTutorialOnce("day_shelf", "Подойди к полке нужного жанра и нажми E");
                        break;
                    }
                }
                if (save.visitors.Count > 0 && Vector2.Distance(player.position, counterPoint.position) <= 1.8f)
                {
                    ShowTutorialOnce("day_customer", "Подойди к прилавку и забери список заказа");
                }
            }
        }

        private bool InteractionAvailable(InteractionTarget target)
        {
            switch (target.kind)
            {
                case InteractionKind.Pile:
                case InteractionKind.Shelf:
                case InteractionKind.Counter:
                    return phase == GamePhase.DayPlay && (target.shelf == null || ShelfUnlocked(target.shelf.genre));
                case InteractionKind.UpgradeStand:
                    return phase == GamePhase.MorningPrep;
                case InteractionKind.MysteryPerson:
                    return phase == GamePhase.EveningPrep && !save.foreignCassetteReceivedToday;
                case InteractionKind.Television:
                    return phase == GamePhase.NightPlay;
                case InteractionKind.Door:
                    return phase == GamePhase.NightPlay;
                default:
                    return false;
            }
        }

        private void UpdateInteractionPrompt()
        {
            if (hoveredCassette != null)
            {
                promptText.text = save.hands.Count >= CarryCapacity()
                    ? "Руки заняты · Q — положить верхнюю кассету на пол"
                    : "E — взять выделенную кассету";
                interactionHalo.gameObject.SetActive(true);
                interactionHalo.transform.position = hoveredCassette.transform.position;
                return;
            }
            if (nearestInteraction == null)
            {
                promptText.text = PhaseHint();
                return;
            }
            switch (nearestInteraction.kind)
            {
                case InteractionKind.Pile:
                    promptText.text = "Наведите курсор на кассету рядом · E — взять";
                    break;
                case InteractionKind.Shelf:
                    promptText.text = save.hands.Count > 0
                        ? $"E — поставить · Shift + E — взять · {VhsNames.Genre(nearestInteraction.shelf.genre)}"
                        : $"E — снять кассету с полки «{VhsNames.Genre(nearestInteraction.shelf.genre)}»";
                    break;
                case InteractionKind.Counter:
                    promptText.text = save.visitors.Count > 0 && !save.visitors[0].hasReadOrder
                        ? "E — забрать список заказа"
                        : "E — отдать верхнюю кассету";
                    break;
                case InteractionKind.UpgradeStand:
                    promptText.text = "E — открыть улучшения";
                    break;
                case InteractionKind.MysteryPerson:
                    promptText.text = "E — поговорить";
                    break;
                case InteractionKind.Television:
                    promptText.text = save.foreignCassetteWatchedToday ? "Запись уже просмотрена" : "E — вставить чужую кассету";
                    break;
                case InteractionKind.Door:
                    promptText.text = save.foreignCassetteWatchedToday ? "E — завершить день" : "Сначала посмотрите кассету";
                    break;
            }
        }

        private string PhaseHint()
        {
            switch (phase)
            {
                case GamePhase.MorningPrep: return "Утром доступны улучшения. Справа — начать смену.";
                case GamePhase.DayPlay: return save.hands.Count > 0 ? "ПКМ — рассмотреть · Q — положить кассету на пол" : string.Empty;
                case GamePhase.EveningPrep: return save.foreignCassetteReceivedToday ? "Идите к телевизору" : "Найдите загадочного человека";
                case GamePhase.NightPlay: return save.foreignCassetteWatchedToday ? "Идите к двери" : "Вставьте кассету в телевизор";
                default: return string.Empty;
            }
        }

        private void Interact()
        {
            if (nearestInteraction == null)
            {
                return;
            }
            switch (nearestInteraction.kind)
            {
                case InteractionKind.Pile: TakeFromPile(); break;
                case InteractionKind.Shelf: InteractWithShelf(nearestInteraction.shelf); break;
                case InteractionKind.Counter: InteractWithCounter(); break;
                case InteractionKind.UpgradeStand: OpenUpgradeMenu(); break;
                case InteractionKind.MysteryPerson: OpenMysteryDialogue(); break;
                case InteractionKind.Television: InteractWithTelevision(); break;
                case InteractionKind.Door: InteractWithDoor(); break;
            }
        }

        private void HandleInspectInput()
        {
            if (Mouse.current == null || phase != GamePhase.DayPlay || save == null || save.hands.Count == 0)
            {
                inspectPanel.SetActive(false);
                return;
            }
            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                if (IsBlockingPanelOpen()) return;
                CassetteData cassette = save.hands[0];
                inspectCover.sprite = VhsSpriteFactory.Cassette(cassette.genre, cassette.isForeign);
                inspectTitle.text = cassette.isForeign ? "ЧУЖАЯ КАССЕТА" : VhsNames.Genre(cassette.genre).ToUpperInvariant();
                inspectDescription.text = CassetteClue(cassette.genre);
                inspectPanel.SetActive(true);
                ShowTutorialOnce("day_genre_clue", "Определи жанр по обложке");
            }
            if (inspectPanel.activeSelf && !Mouse.current.rightButton.isPressed)
            {
                inspectPanel.SetActive(false);
            }
        }

        private static string CassetteClue(CassetteGenre genre)
        {
            switch (genre)
            {
                case CassetteGenre.Action: return "Красные полосы, резкие диагонали и след от условного взрыва — боевик.";
                case CassetteGenre.Comedy: return "Тёплая жёлтая наклейка и нелепая улыбка на обложке — комедия.";
                case CassetteGenre.Drama: return "Фиолетовая рамка, дождь и серьёзный силуэт — драма.";
                case CassetteGenre.Audio: return "Бирюзовая волна и значок кассетного плеера — аудиокассета.";
                default: return string.Empty;
            }
        }

        private void OpenUpgradeMenu()
        {
            if (phase != GamePhase.MorningPrep)
            {
                return;
            }
            RefreshUpgradeMenu();
            upgradePanel.SetActive(true);
        }

        private void RefreshUpgradeMenu()
        {
            if (save == null)
            {
                return;
            }
            upgradeMoneyText.text = $"${save.totalMoney}";
            if (upgradeTree != null) upgradeTree.Refresh();
        }

        public bool TryPurchaseUpgrade(UpgradeType type, int targetLevel)
        {
            if (save == null || phase != GamePhase.MorningPrep || targetLevel != UpgradeLevel(type) + 1) return false;
            int previous = UpgradeLevel(type);
            PurchaseUpgrade(type);
            return UpgradeLevel(type) > previous;
        }

        private void PurchaseUpgrade(UpgradeType type)
        {
            if (phase != GamePhase.MorningPrep || save == null)
            {
                return;
            }
            UpgradeTrack track = config.GetTrack(type);
            int level = UpgradeLevel(type);
            int cost = track != null ? track.CostForNextLevel(level) : -1;
            if (cost < 0 || save.totalMoney < cost)
            {
                return;
            }
            save.totalMoney -= cost;
            save.upgradeLevels[(int)type] = level + 1;
            EnsureShelfData();
            RefreshShelfAvailability();
            RefreshAllShelfVisuals();
            RefreshPileVisual();
            RefreshHandsVisual();
            RefreshUpgradeMenu();
            SaveNow(false);
        }

        private void EnsureShelfData()
        {
            if (save == null)
            {
                return;
            }
            int capacity = ShelfCapacity();
            for (int genreIndex = 0; genreIndex < 4; genreIndex++)
            {
                CassetteGenre genre = (CassetteGenre)genreIndex;
                ShelfData data = null;
                for (int i = 0; i < save.shelves.Count; i++)
                {
                    if (save.shelves[i].genre == genre)
                    {
                        data = save.shelves[i];
                        break;
                    }
                }
                if (data == null)
                {
                    data = new ShelfData { genre = genre };
                    save.shelves.Add(data);
                }
                data.slots ??= new List<ShelfSlotData>();
                while (data.slots.Count < capacity)
                {
                    data.slots.Add(new ShelfSlotData());
                }
            }
        }

        private ShelfData GetShelfData(CassetteGenre genre)
        {
            EnsureShelfData();
            for (int i = 0; i < save.shelves.Count; i++)
            {
                if (save.shelves[i].genre == genre)
                {
                    return save.shelves[i];
                }
            }
            return null;
        }

        private void RefreshAllShelfVisuals()
        {
            for (int i = 0; i < shelves.Count; i++)
            {
                RefreshShelfVisual(shelves[i]);
            }
            RefreshShelfAvailability();
        }

        private void RefreshShelfVisual(ShelfRuntime shelf)
        {
            if (save == null)
            {
                return;
            }
            for (int i = shelf.slotRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(shelf.slotRoot.GetChild(i).gameObject);
            }
            ShelfData data = GetShelfData(shelf.genre);
            int occupied = 0;
            for (int i = 0; i < data.slots.Count; i++)
            {
                ShelfSlotData slot = data.slots[i];
                if (!slot.occupied || slot.cassette == null)
                {
                    continue;
                }
                occupied++;
                GameObject marker = new GameObject("Slot " + (i + 1));
                marker.transform.SetParent(shelf.slotRoot, false);
                const int columns = 10;
                int column = i % columns;
                int row = i / columns;
                int rows = Mathf.CeilToInt(data.slots.Count / (float)columns);
                int upperRows = Mathf.CeilToInt(rows / 2f);
                bool upper = row < upperRows;
                int sectionRows = upper ? upperRows : rows - upperRows;
                int sectionRow = upper ? row : row - upperRows;
                float sectionCenter = upper ? 1.12f : 0.565f;
                marker.transform.localPosition = new Vector3(-1.01f + column * (2.02f / (columns - 1)),
                    sectionCenter + ((sectionRows - 1) * 0.5f - sectionRow) * (0.32f / sectionRows), 0f);
                marker.transform.localScale = new Vector3(0.59f, 0.4f / sectionRows, 1f);
                SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
                renderer.sprite = VhsSpriteFactory.SlotMarker(slot.cassette.genre, slot.cassette.isMisplaced);
                renderer.sortingOrder = 1;
            }
            debugShelfCounts[(int)shelf.genre] = occupied;
            shelf.label.text = VhsNames.Genre(shelf.genre);
        }

        private void RefreshShelfAvailability()
        {
            for (int i = 0; i < shelves.Count; i++)
            {
                bool unlocked = save != null && ShelfUnlocked(shelves[i].genre);
                shelves[i].root.SetActive(unlocked);
                shelves[i].interactionPoint.gameObject.SetActive(unlocked);
            }
            RebuildNavigationObstacles();
        }

        private void RefreshPileVisual()
        {
            if (save == null || pileVisualRoot == null) return;
            var ids = new HashSet<string>();
            foreach (CassetteData cassette in save.pile) ids.Add(cassette.id);
            var removed = new List<string>();
            foreach (var pair in pileObjects)
                if (!ids.Contains(pair.Key)) { Destroy(pair.Value.gameObject); removed.Add(pair.Key); }
            foreach (string id in removed) pileObjects.Remove(id);
            for (int i = 0; i < save.pile.Count; i++)
            {
                CassetteData cassette = save.pile[i];
                var random = new System.Random(StableHash(cassette.id));
                int layer = i / 7;
                int column = i % 7;
                float jitter = ((float)random.NextDouble() - 0.5f) * 0.09f;
                var position = new Vector3( (column - 3) * 0.30f + jitter + (layer % 2) * 0.10f,
                    layer * 0.135f + ((float)random.NextDouble() - 0.5f) * 0.06f, 0);
                if (!pileObjects.TryGetValue(cassette.id, out VhsPileCassette view))
                {
                    view = new GameObject("Cassette").AddComponent<VhsPileCassette>();
                    view.transform.SetParent(pileVisualRoot, false);
                    view.Initialize(cassette, pileVisualRoot.InverseTransformPoint(machineOutput.position), position, i, phase == GamePhase.DayPlay);
                    pileObjects.Add(cassette.id, view);
                }
                else view.SetTarget(position, i);
                view.transform.localScale = Vector3.one * (0.37f - Mathf.Min(layer, 10) * 0.003f);
                view.transform.localRotation = Quaternion.Euler(0, 0, (float)random.NextDouble() * 30 - 15);
            }
        }

        private void RefreshHandsVisual()
        {
            if (save == null)
            {
                return;
            }
            bool hasHands = save.hands.Count > 0;
            handCassetteRenderer.gameObject.SetActive(hasHands);
            handWorldLabel.text = hasHands ? save.hands.Count.ToString() : string.Empty;
            if (hasHands)
            {
                CassetteData top = save.hands[0];
                handCassetteRenderer.sprite = VhsSpriteFactory.Cassette(top.genre, top.isForeign);
            }
        }

        private void SetAtmosphere(float amount)
        {
            amount = Mathf.Clamp01(amount);
            nightTintRenderer.color = new Color(0.035f, 0.045f, 0.15f, amount * 0.72f);
            globalLight.intensity = Mathf.Lerp(1f, 0.58f, amount);
            globalLight.color = Color.Lerp(new Color(1f, 0.96f, 0.86f), new Color(0.52f, 0.64f, 0.9f), amount);
        }

        private void UpdatePlayerDepth()
        {
            int order = 100 - Mathf.RoundToInt(player.position.y * 10f);
            playerDepthGroup.sortingOrder = order;
            playerRenderer.sortingOrder = 0;
            handCassetteRenderer.sortingOrder = 2;
            player.Find("Shadow").GetComponent<SpriteRenderer>().sortingOrder = -1;
        }

        private void PulseMachine()
        {
            if (machineRenderer != null)
            {
                float pulse = 0.9f + Mathf.Sin(Time.unscaledTime * 2.8f) * 0.08f;
                machineRenderer.color = new Color(pulse, pulse, 1f, 1f);
            }
        }

        private void UpdateHud()
        {
            if (save == null || !hudRoot.activeSelf)
            {
                return;
            }
            moneyText.text = $"${save.totalMoney}";
            phaseText.text = $"День {save.currentDayIndex}  /  {VhsNames.Phase(phase)}";
            timerText.text = phase == GamePhase.DayPlay ? FormatTime(save.dayTimeRemaining) : string.Empty;
            timerText.color = save.dayTimeRemaining < 90 ? UiPink : UiTeal;
            handsText.text = $"В руках  {save.hands.Count}/{CarryCapacity()}";
            for (int i = 0; i < inventoryIcons.Length; i++)
            {
                bool occupied = i < save.hands.Count;
                inventoryIcons[i].gameObject.SetActive(i < CarryCapacity());
                inventoryIcons[i].color = occupied ? Color.white : new Color(0.5f, 0.6f, 0.65f, 0.25f);
                if (occupied) inventoryIcons[i].sprite = VhsSpriteFactory.Cassette(save.hands[i].genre, save.hands[i].isForeign);
            }
            topBarObject.SetActive(phase != GamePhase.NightPlay && phase != GamePhase.NightCutscene);
            orderText.text = BuildOrderHudText();
            orderPanelObject.SetActive(phase == GamePhase.DayPlay);
            if (save.visitors.Count > 0)
            {
                VisitorData visitor = save.visitors[0];
                patienceFill.fillAmount = Mathf.Clamp01(visitor.patienceRemaining / VisitorPatience());
                patienceFill.color = patienceFill.fillAmount < 0.3f ? UiPink : UiTeal;
                patienceText.text = $"{Mathf.CeilToInt(visitor.patienceRemaining)} сек.  ·  В очереди {save.visitors.Count - 1}/7";
            }
            else
            {
                patienceFill.fillAmount = 0;
                patienceText.text = "Ожидаем посетителя";
            }
            if (shelfBrowserPanel.activeSelf) RefreshShelfBrowser();
            promptText.transform.parent.gameObject.SetActive(phase != GamePhase.NightCutscene && !string.IsNullOrWhiteSpace(promptText.text));
            startDayButton.gameObject.SetActive(phase == GamePhase.MorningPrep && !upgradePanel.activeSelf);
        }

        private string BuildOrderHudText()
        {
            if (phase != GamePhase.DayPlay)
            {
                return phase == GamePhase.MorningPrep ? "Подготовьтесь и начните смену" : string.Empty;
            }
            if (save.visitors.Count == 0)
            {
                return "Очередь пуста\nНовый посетитель скоро придёт";
            }
            VisitorData visitor = save.visitors[0];
            if (!visitor.hasReadOrder)
            {
                return "Посетитель ждёт.\n\nПодойдите к прилавку\nи нажмите E.";
            }
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < visitor.remainingByGenre.Length; i++)
            {
                if (visitor.totalByGenre[i] <= 0)
                {
                    continue;
                }
                builder.Append(VhsNames.Genre((CassetteGenre)i));
                builder.Append(": ");
                builder.Append(visitor.totalByGenre[i] - visitor.remainingByGenre[i]);
                builder.Append('/');
                builder.Append(visitor.totalByGenre[i]);
                builder.AppendLine();
            }
            return builder.ToString();
        }

        private void UpdateResultsText()
        {
            if (save == null)
            {
                return;
            }
            DayStatsData stats = save.dayStats;
            resultsText.text =
                $"Заказов выполнено:  <color=#52C8C4>{stats.completedOrders}</color>\n" +
                $"Заказов провалено:  <color=#E15A72>{stats.failedOrders}</color>\n\n" +
                $"Заработано за день:  <color=#F0A846>${stats.moneyEarned}</color>\n\n" +
                $"Кассет расставлено верно:  {stats.correctlyShelved}\n" +
                $"Кассет расставлено с ошибкой:  {stats.misplacedShelved}";
        }

        private void UpdateDebugFields()
        {
            debugPhase = phase;
            debugPileCount = save != null ? save.pile.Count : 0;
            debugMachineOverflow = save != null ? save.machineOverflow + save.machineStoredCassettes.Count : 0;
            debugQueueCount = save != null ? save.visitors.Count : 0;
            if (save != null) foreach (ShelfData shelf in save.shelves)
            {
                int count = 0;
                foreach (ShelfSlotData slot in shelf.slots) if (slot.occupied) count++;
                debugShelfCounts[(int)shelf.genre] = count;
            }
        }

        private void ShowTutorialOnce(string key, string text)
        {
            if (save == null || save.tutorialFlagsShown.Contains(key))
            {
                return;
            }
            foreach (var pending in tutorialQueue) if (pending.Key == key) return;
            tutorialQueue.Enqueue(new KeyValuePair<string, string>(key, text));
            if (!tutorialPanel.activeSelf)
            {
                ShowNextTutorialToast();
            }
        }

        private void ShowNextTutorialToast()
        {
            if (tutorialQueue.Count == 0)
            {
                tutorialPanel.SetActive(false);
                return;
            }
            var tutorial = tutorialQueue.Dequeue();
            save.tutorialFlagsShown.Add(tutorial.Key);
            tutorialText.text = tutorial.Value;
            tutorialPanel.SetActive(true);
            tutorialPanel.transform.SetParent(canvas.transform, false);
            tutorialPanel.transform.SetAsLastSibling();
            RectTransform rect = tutorialPanel.GetComponent<RectTransform>();

            tutorialHideAt = Time.unscaledTime + 4.2f;
        }

        private void UpdateTutorialToast()
        {
            if (tutorialPanel != null && tutorialPanel.activeSelf && Time.unscaledTime >= tutorialHideAt)
            {
                tutorialPanel.SetActive(false);
                ShowNextTutorialToast();
            }
        }

        private void HandleEscape()
        {
            if (shelfBrowserPanel.activeSelf)
            {
                shelfBrowserPanel.SetActive(false);
                return;
            }
            if (saveNameDialog.IsOpen)
            {
                saveNameDialog.Close();
                return;
            }
            if (upgradePanel.activeSelf)
            {
                upgradePanel.SetActive(false);
                return;
            }
            if (dialoguePanel.activeSelf)
            {
                dialoguePanel.SetActive(false);
                return;
            }
            if (phase == GamePhase.NightCutscene || phase == GamePhase.DayResults)
            {
                return;
            }
            TogglePause();
        }

        private void TogglePause()
        {
            if (phase == GamePhase.MainMenu)
            {
                return;
            }
            paused = !paused;
            pausePanel.SetActive(paused);
            if (paused)
            {
                previousTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = previousTimeScale;
            }
        }

        private void ReturnToMainMenu()
        {
            SaveNow(false);
            paused = false;
            Time.timeScale = 1f;
            VhsSceneFlow.OpenMenu();
        }

        private void SaveNow(bool showFeedback)
        {
            if (save == null)
            {
                return;
            }
            if (phase != GamePhase.MainMenu)
            {
                save.phase = phase == GamePhase.NightCutscene ? GamePhase.NightPlay : phase;
            }
            save.playerX = player.position.x;
            save.playerY = player.position.y;
            VhsSaveSystem.Save(save);
            if (showFeedback)
            {
                promptText.text = "Игра сохранена.";
            }

        }

        private bool IsBlockingPanelOpen()
        {
            return paused || upgradePanel.activeSelf || dialoguePanel.activeSelf || resultsPanel.activeSelf || cutscenePanel.activeSelf ||
                   saveNameDialog.IsOpen || shelfBrowserPanel.activeSelf;
        }

        private int UpgradeLevel(UpgradeType type)
        {
            return save == null ? 0 : config.UpgradeLevel(save.upgradeLevels, type);
        }

        private float UpgradeValue(UpgradeType type)
        {
            return config.UpgradeValue(type, UpgradeLevel(type));
        }

        private bool IsUpgradeUnlocked(UpgradeType type)
        {
            return UpgradeValue(type) > 0.5f;
        }

        private int CarryCapacity()
        {
            return Mathf.Max(1, Mathf.RoundToInt(UpgradeValue(UpgradeType.CarryCapacity)));
        }

        private int PileCapacity()
        {
            return Mathf.Max(1, Mathf.RoundToInt(UpgradeValue(UpgradeType.BasketCapacity)));
        }

        private int ShelfCapacity()
        {
            return Mathf.Max(1, Mathf.RoundToInt(UpgradeValue(UpgradeType.ShelfCapacity)));
        }

        private float VisitorPatience()
        {
            return Mathf.Max(1f, UpgradeValue(UpgradeType.VisitorPatience));
        }

        private float VisitorSpawnInterval()
        {
            return Mathf.Max(2f, config.baseVisitorSpawnInterval * UpgradeValue(UpgradeType.Signage));
        }

        private float OrderPayoutMultiplier()
        {
            return Mathf.Max(0.1f, UpgradeValue(UpgradeType.OrderPayout));
        }

        private float MachineInterval()
        {
            return Mathf.Max(config.machineMinimumIntervalSeconds,
                config.machineStartIntervalSeconds - (save.currentDayIndex - 1) * config.machineIntervalDecreasePerDay);
        }

        private bool ShelfUnlocked(CassetteGenre genre)
        {
            switch (genre)
            {
                case CassetteGenre.Action:
                case CassetteGenre.Comedy:
                    return true;
                case CassetteGenre.Drama:
                    return IsUpgradeUnlocked(UpgradeType.ExtraGenre);
                case CassetteGenre.Audio:
                    return IsUpgradeUnlocked(UpgradeType.AudioCassettes);
                default:
                    return false;
            }
        }

        private List<CassetteGenre> UnlockedGenres()
        {
            List<CassetteGenre> result = new List<CassetteGenre> { CassetteGenre.Action, CassetteGenre.Comedy };
            if (IsUpgradeUnlocked(UpgradeType.ExtraGenre)) result.Add(CassetteGenre.Drama);
            if (IsUpgradeUnlocked(UpgradeType.AudioCassettes)) result.Add(CassetteGenre.Audio);
            return result;
        }

        private static CassetteData CreateCassette(CassetteGenre genre)
        {
            return new CassetteData
            {
                id = Guid.NewGuid().ToString("N"),
                genre = genre,
                isForeign = false,
                isMisplaced = false,
                placementRewardClaimed = false
            };
        }

        private static int FirstEmptySlot(ShelfData data)
        {
            for (int i = 0; i < data.slots.Count; i++)
            {
                if (!data.slots[i].occupied)
                {
                    return i;
                }
            }
            return -1;
        }

        private static int FirstOccupiedSlot(ShelfData data)
        {
            for (int i = 0; i < data.slots.Count; i++)
            {
                if (data.slots[i].occupied && data.slots[i].cassette != null)
                {
                    return i;
                }
            }
            return -1;
        }

        private static string FormatTime(float seconds)
        {
            int value = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{value / 60:00}:{value % 60:00}";
        }

        private static int StableHash(string value)
        {
            unchecked
            {
                int hash = 23;
                if (!string.IsNullOrEmpty(value))
                {
                    for (int i = 0; i < value.Length; i++)
                    {
                        hash = hash * 31 + value[i];
                    }
                }
                return hash;
            }
        }

        public void DebugStartNewGame()
        {
            NewGame();
        }

        public void DebugAdvancePhase()
        {
            if (save == null)
            {
                NewGame();
                return;
            }
            switch (phase)
            {
                case GamePhase.MorningPrep:
                    StartDay();
                    break;
                case GamePhase.DayPlay:
                    EndDay();
                    break;
                case GamePhase.DayResults:
                    ProceedToEvening();
                    break;
                case GamePhase.EveningPrep:
                    if (!save.foreignCassetteReceivedToday)
                    {
                        save.foreignCassetteReceivedToday = true;
                    }
                    BeginNight();
                    break;
                case GamePhase.NightPlay:
                    save.foreignCassetteWatchedToday = true;
                    InteractWithDoor();
                    break;
                case GamePhase.NightCutscene:
                    FinishNightCutscene();
                    break;
            }
        }
    }
}
