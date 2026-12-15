#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VhsInheritance
{
    // One-time authoring only. Gameplay never calls the scene construction code.
    public sealed partial class VhsGameController
    {
        public bool HasAuthoredScene => worldRoot != null && canvas != null;

        public void AuthorScene()
        {
            if (HasAuthoredScene) return;
            BuildWorld();
            BuildUI();
            hudRoot.SetActive(true);
            foreach (var shelf in shelves) shelf.root.SetActive(true);
        }

        private void BindButton(UnityEngine.UI.Button button, string action, int argument = 0)
        {
            buttonBindings.Add(new UiBinding { button = button, action = action, argument = argument });
        }

        private void BuildWorld()
        {
            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(transform, false);

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(transform, false);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            gameCamera = cameraObject.GetComponent<Camera>();
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = 6.6f;
            gameCamera.clearFlags = CameraClearFlags.SolidColor;
            gameCamera.backgroundColor = new Color32(98, 83, 119, 255);

            GameObject lightObject = new GameObject("Global Light 2D", typeof(Light2D));
            lightObject.transform.SetParent(worldRoot, false);
            globalLight = lightObject.GetComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;
            globalLight.color = new Color(1f, 0.96f, 0.86f, 1f);

            salonBackground = CreateSpriteObject("Salon Background", VhsSpriteFactory.Background(), Vector3.zero, -100, worldRoot);
            interactionHalo = CreateSpriteObject("Interaction Marker", VhsSpriteFactory.Shadow(), Vector3.zero, 20, worldRoot);
            interactionHalo.color = UiTeal;
            interactionHalo.transform.localScale = new Vector3(0.9f, 1.5f, 1f);
            interactionHalo.gameObject.SetActive(false);

            SpriteRenderer warmGlow = CreateSpriteObject("Warm Pool Of Light", VhsSpriteFactory.Glow(), new Vector3(1.8f, -1.25f, 0f), -80, worldRoot);
            warmGlow.transform.localScale = new Vector3(2.7f, 1.75f, 1f);
            warmGlow.color = new Color(1f, 0.75f, 0.42f, 0.8f);

            CreateDecoration("Entrance Rug", VhsDecorationKind.Rug, new Vector3(0f, -3.68f, 0f), 8, new Vector3(1.35f, 1.15f, 1f));
            CreateDecoration("Left Poster", VhsDecorationKind.Poster, new Vector3(-8.05f, 2.55f, 0f), 45, Vector3.one * 0.9f);
            CreateDecoration("Left Plant", VhsDecorationKind.Plant, new Vector3(-8.05f, -1.95f, 0f), 76, Vector3.one * 0.95f);
            CreateDecoration("Right Plant", VhsDecorationKind.Plant, new Vector3(8.65f, -1.05f, 0f), 112, Vector3.one * 0.72f);
            CreateDecoration("Back Trash Can", VhsDecorationKind.TrashCan, new Vector3(4.15f, 2.55f, 0f), 73, Vector3.one * 0.78f);
            CreateDecoration("Storage Box", VhsDecorationKind.CardboardBox, new Vector3(-8.5f, 0.3f, 0f), 92, Vector3.one * 0.65f);
            CreateDecoration("Loose Cables", VhsDecorationKind.CableCoil, new Vector3(7.25f, -0.95f, 0f), 54, Vector3.one * 0.9f);

            nightTintRenderer = CreateSpriteObject("Night Tint", VhsSpriteFactory.White(), new Vector3(0f, 0f, 0f), 800, worldRoot);
            nightTintRenderer.color = new Color(0.03f, 0.04f, 0.13f, 0f);

            salonVignette = CreateSpriteObject("Painted Vignette", VhsSpriteFactory.Vignette(), Vector3.zero, 790, worldRoot);
            salonVignette.color = Color.white;
            FitBackdrop(gameCamera.orthographicSize);

            SpriteRenderer counter = CreateSpriteObject("Counter", VhsSpriteFactory.Fixture(VhsFixtureKind.Counter), new Vector3(0f, 2.92f, 0f), 70, worldRoot);
            counter.transform.localScale = new Vector3(1f, 0.72f, 1f);
            AddFixtureShadow(counter.transform, new Vector3(0f, -0.2f, 0f), new Vector3(3.2f, 1.05f, 1f), 68);
            counterPoint = CreatePoint("Counter Interaction", new Vector2(0f, 2.4f));
            counterPoint.SetParent(counter.transform, true);
            RegisterFootprint(counter, new Vector2(4.95f, 0.52f), new Vector2(0f, 0.2f));
            interactions.Add(new InteractionTarget { kind = InteractionKind.Counter, point = counterPoint });

            AddShelf(CassetteGenre.Action, new Vector2(-5.72f, 0.72f), new Vector2(-4f, 0.65f), new Rect(-6.9f, -0.2f, 2.35f, 2.5f));
            AddShelf(CassetteGenre.Comedy, new Vector2(5.72f, 0.72f), new Vector2(4f, 0.65f), new Rect(4.55f, -0.2f, 2.35f, 2.5f));
            AddShelf(CassetteGenre.Drama, new Vector2(-6.25f, -1.8f), new Vector2(-6.25f, -2.65f), new Rect(-7.35f, -3.08f, 2.25f, 2.25f));
            AddShelf(CassetteGenre.Audio, new Vector2(-3.45f, -1.8f), new Vector2(-3.45f, -2.65f), new Rect(-4.55f, -3.08f, 2.25f, 2.25f));

            machineRenderer = CreateSpriteObject("Mystic Machine", VhsSpriteFactory.Fixture(VhsFixtureKind.Machine), new Vector3(7.45f, -3.2f, 0f), 64, worldRoot);
            AddFixtureShadow(machineRenderer.transform, new Vector3(0f, -0.18f, 0f), new Vector3(1.75f, 1.2f, 1f), 62);
            RegisterFootprint(machineRenderer, new Vector2(1.82f, 0.62f), new Vector2(0f, 0.19f));

            pileVisualRoot = new GameObject("Individual Cassette Pile").transform;
            pileVisualRoot.SetParent(worldRoot, false);
            pileVisualRoot.position = new Vector3(5.35f, -3.32f, 0);
            machineOutput = CreatePoint("Cassette Output", new Vector2(6.9f, -1.75f));
            machineOutput.SetParent(machineRenderer.transform, true);
            pileVisualRoot.gameObject.AddComponent<SortingGroup>().sortingOrder = 134;
            pilePoint = CreatePoint("Pile Interaction", new Vector2(4.7f, -2.85f));
            pilePoint.SetParent(pileVisualRoot, true);
            interactions.Add(new InteractionTarget { kind = InteractionKind.Pile, point = pilePoint });

            SpriteRenderer stand = CreateSpriteObject("Upgrade Stand", VhsSpriteFactory.Fixture(VhsFixtureKind.UpgradeStand), new Vector3(-7.95f, -3.55f, 0f), 66, worldRoot);
            AddFixtureShadow(stand.transform, new Vector3(0f, -0.1f, 0f), new Vector3(1.35f, 0.8f, 1f), 64);
            upgradePoint = CreatePoint("Upgrade Interaction", new Vector2(-7.8f, -2.7f));
            upgradePoint.SetParent(stand.transform, true);
            RegisterFootprint(stand, new Vector2(1.56f, 0.48f), new Vector2(0f, 0.1f));
            interactions.Add(new InteractionTarget { kind = InteractionKind.UpgradeStand, point = upgradePoint });

            SpriteRenderer television = CreateSpriteObject("Television", VhsSpriteFactory.Fixture(VhsFixtureKind.Television), new Vector3(2.95f, -3.5f, 0f), 66, worldRoot);
            AddFixtureShadow(television.transform, new Vector3(0f, -0.13f, 0f), new Vector3(1.5f, 0.9f, 1f), 64);
            televisionPoint = CreatePoint("Television Interaction", new Vector2(2.95f, -4.35f));
            televisionPoint.SetParent(television.transform, true);
            televisionScreen = CreatePoint("Screen Zoom Target", new Vector2(2.95f, -2.1f));
            televisionScreen.SetParent(television.transform, true);
            RegisterFootprint(television, new Vector2(1.85f, 0.5f), new Vector2(0f, 0.11f));
            interactions.Add(new InteractionTarget { kind = InteractionKind.Television, point = televisionPoint });

            Vector3 doorPosition = new Vector3(6f, 3.46f, 0f);
            SpriteRenderer door = CreateSpriteObject("Service Door", VhsSpriteFactory.Fixture(VhsFixtureKind.Door), doorPosition,
                WorldSortingOrder(doorPosition.y), worldRoot);
            AddFixtureShadow(door.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.25f, 0.7f, 1f), 60);
            doorPoint = CreatePoint("Door Interaction", (Vector2)doorPosition + Vector2.down * 0.66f);
            doorPoint.SetParent(door.transform, true);
            interactions.Add(new InteractionTarget { kind = InteractionKind.Door, point = doorPoint });

            mysteryObject = new GameObject("Mysterious Person");
            mysteryObject.transform.SetParent(worldRoot, false);
            mysteryObject.transform.position = new Vector3(0.95f, -3.34f, 0f);
            SpriteRenderer mysteryRenderer = mysteryObject.AddComponent<SpriteRenderer>();
            mysteryRenderer.sprite = VhsSpriteFactory.MysteryPerson();
            mysteryRenderer.sortingOrder = 108;
            mysteryPoint = CreatePoint("Mystery Interaction", new Vector2(0.1f, -3.12f));
            mysteryPoint.SetParent(mysteryObject.transform, true);
            interactions.Add(new InteractionTarget { kind = InteractionKind.MysteryPerson, point = mysteryPoint });
            mysteryObject.SetActive(false);

            BuildVisitorVisuals();

            playerSpawn = CreatePoint("Initial Player Spawn", new Vector2(0, -0.85f));
            morningSpawn = CreatePoint("Morning Player Spawn", new Vector2(0, -2.7f));
            eveningSpawn = CreatePoint("Evening Player Spawn", new Vector2(0, -2.2f));
            player = new GameObject("Player").transform;
            player.SetParent(worldRoot, false);
            player.position = new Vector3(0f, -0.85f, 0f);
            SpriteRenderer shadow = CreateSpriteObject("Shadow", VhsSpriteFactory.Shadow(), new Vector3(0f, 0.08f, 0f), 79, player);
            shadow.color = Color.white;
            playerDepthGroup = player.gameObject.AddComponent<SortingGroup>();
            var playerBody = player.gameObject.AddComponent<Rigidbody2D>();
            playerBody.bodyType = RigidbodyType2D.Kinematic;
            playerBody.gravityScale = 0;
            playerBody.constraints = RigidbodyConstraints2D.FreezeRotation;
            var feet = player.gameObject.AddComponent<CircleCollider2D>();
            feet.radius = 0.23f;
            feet.offset = new Vector2(0, 0.1f);
            feet.isTrigger = true;
            playerRenderer = player.gameObject.AddComponent<SpriteRenderer>();
            playerRenderer.sprite = VhsSpriteFactory.Player();
            playerRenderer.sortingOrder = 100;
            handCassetteRenderer = CreateSpriteObject("Held Cassette", VhsSpriteFactory.Cassette(CassetteGenre.Action), new Vector3(0.48f, 0.36f, 0f), 102, player);
            handCassetteRenderer.transform.localScale = Vector3.one * 0.29f;
            handCassetteRenderer.gameObject.SetActive(false);
            handWorldLabel = VhsUIFactory.WorldText("HeldCount", player, string.Empty, 1.2f, UiCream, new Vector3(0.62f, 0.59f, 0f), new Vector2(0.6f, 0.3f));

            assistantObject = new GameObject("Counter Assistant");
            assistantObject.transform.SetParent(worldRoot, false);
            assistantObject.transform.position = new Vector3(1.3f, 2.05f, 0f);
            SpriteRenderer assistantShadow = CreateSpriteObject("Shadow", VhsSpriteFactory.Shadow(), new Vector3(0f, 0.08f, 0f), -1, assistantObject.transform);
            assistantShadow.color = Color.white;
            assistantDepthGroup = assistantObject.AddComponent<SortingGroup>();
            assistantDepthGroup.sortingOrder = WorldSortingOrder(assistantObject.transform.position.y);
            assistantRenderer = assistantObject.AddComponent<SpriteRenderer>();
            assistantRenderer.sprite = VhsSpriteFactory.Assistant();
            assistantObject.SetActive(false);
        }

        private void AddShelf(CassetteGenre genre, Vector2 position, Vector2 interactionPosition, Rect obstacle)
        {
            GameObject root = new GameObject(VhsNames.Genre(genre) + " Shelf");
            root.transform.SetParent(worldRoot, false);
            root.transform.position = position;
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = VhsSpriteFactory.Fixture(VhsFixtureKind.Shelf);
            renderer.sortingOrder = 60;
            AddFixtureShadow(root.transform, new Vector3(0f, -0.12f, 0f), new Vector3(1.45f, 1.02f, 1f), 58);
            Transform slotRoot = new GameObject("Slots").transform;
            slotRoot.SetParent(root.transform, false);
            TextMeshPro label = VhsUIFactory.WorldText("Label", root.transform, VhsNames.Genre(genre), 2.6f, UiInk, new Vector3(0f, 1.67f, 0f), new Vector2(3f, 0.55f));
            Transform point = CreatePoint(VhsNames.Genre(genre) + " Shelf Interaction", interactionPosition);
            point.SetParent(root.transform, true);
            BoxCollider2D footprint = RegisterFootprint(renderer, new Vector2(2.58f, 0.52f), new Vector2(0, 0.14f));
            ShelfRuntime runtime = new ShelfRuntime
            {
                genre = genre,
                root = root,
                interactionPoint = point,
                slotRoot = slotRoot,
                renderer = renderer,
                label = label,
                obstacle = obstacle,
                footprint = footprint
            };
            shelves.Add(runtime);
            interactions.Add(new InteractionTarget { kind = InteractionKind.Shelf, point = point, shelfGenre = genre, shelf = runtime });

        }

        private void BuildVisitorVisuals()
        {
            for (int i = 0; i < config.maxVisibleVisitors; i++)
            {
                GameObject visual = new GameObject("Visitor " + (i + 1));
                Transform slot = CreatePoint("Queue Position " + (i + 1), new Vector2(i == 0 ? 0 : (i % 2 == 1 ? 1 : -1) * Mathf.Ceil(i / 2f) * 1.08f, 4.30f));
                visual.transform.SetParent(slot, false);
                SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = VhsSpriteFactory.Visitor(i);
                renderer.sortingOrder = 120 - i;
                visual.transform.localScale = Vector3.one * 0.60f;
                visual.SetActive(false);
                visitorVisuals.Add(visual);
            }

            visitorBubble = new GameObject("Order Bubble");
            visitorBubble.transform.SetParent(worldRoot, false);
            visitorBubble.transform.position = new Vector3(0.7f, 4.25f, 0);
            SpriteRenderer bubbleRenderer = visitorBubble.AddComponent<SpriteRenderer>();
            bubbleRenderer.sprite = VhsSpriteFactory.SpeechBubble();
            bubbleRenderer.sortingOrder = 145;
            visitorBubble.SetActive(false);
        }

        private SpriteRenderer CreateSpriteObject(string name, Sprite sprite, Vector3 position, int sortingOrder, Transform parent)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void CreateDecoration(string name, VhsDecorationKind kind, Vector3 position, int sortingOrder, Vector3 scale)
        {
            SpriteRenderer decoration = CreateSpriteObject(name, VhsSpriteFactory.Decoration(kind), position, sortingOrder, worldRoot);
            decoration.transform.localScale = scale;
            if (kind == VhsDecorationKind.Plant) RegisterFootprint(decoration, new Vector2(1.16f, 0.34f), new Vector2(0, 0.13f));
            if (kind == VhsDecorationKind.TrashCan) RegisterFootprint(decoration, new Vector2(0.83f, 0.32f), new Vector2(0, 0.11f));
            if (kind == VhsDecorationKind.CardboardBox) RegisterFootprint(decoration, new Vector2(1.35f, 0.34f), new Vector2(0, 0.1f));
        }

        private void AddFixtureShadow(Transform parent, Vector3 localPosition, Vector3 scale, int sortingOrder)
        {
            SpriteRenderer shadow = CreateSpriteObject("Painted Shadow", VhsSpriteFactory.Shadow(), localPosition, sortingOrder, parent);
            shadow.transform.localScale = scale;
            shadow.color = Color.white;
            shadow.sortingOrder = -1;
        }

        private Transform CreatePoint(string name, Vector2 position)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(worldRoot, false);
            point.position = position;
            return point;
        }

        private void BuildUI()
        {
            Transform uiRoot = new GameObject("UI").transform;
            uiRoot.SetParent(transform, false);
            canvas = VhsUIFactory.CreateCanvas(uiRoot);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = gameCamera;
            canvas.planeDistance = 1f;
            RectTransform canvasTransform = canvas.GetComponent<RectTransform>();
            BuildHud(canvasTransform);
            BuildPauseMenu(canvasTransform);
            BuildUpgradeMenu(canvasTransform);
            BuildResults(canvasTransform);
            BuildDialogue(canvasTransform);
            BuildInspect(canvasTransform);
            BuildCutscene(canvasTransform);
            BuildShelfBrowser(canvasTransform);
        }

        public void AuthorHudInPlace()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play before editing the HUD.");
            var previous = hudRoot;
            UnityEditor.Undo.RecordObject(this, "Update salon HUD");
            buttonBindings.RemoveAll(binding => binding.action == "StartDay");
            BuildHud(previous.transform.parent);
            hudRoot.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());
            UnityEditor.Undo.RegisterCreatedObjectUndo(hudRoot, "Create salon HUD");
            UnityEditor.Undo.DestroyObjectImmediate(previous);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private void BuildHud(Transform parent)
        {
            var center = Vector2.one * 0.5f;
            var top = new Vector2(0.5f, 1);
            var bottom = new Vector2(0.5f, 0);
            var left = new Vector2(0, 1);
            var root = VhsUIFactory.Rect("HUD", parent, Vector2.zero, Vector2.one, center, Vector2.zero, Vector2.zero);
            hudRoot = root.gameObject;
            var bar = VhsUIFactory.Rect("TopBar", root, left, Vector2.one, top, Vector2.zero, new Vector2(0, 128));
            topBarObject = bar.gameObject;
            var wallet = HudImage("Wallet", bar, "money_background", left, 64, -32);
            HudImage("Coin", wallet, "coin_icon", left, 16, -16);
            moneyText = HudLabel("Money", wallet, "0", 40, 58, 0, 156, 64, TextAlignmentOptions.Left);
            moneyText.color = new Color32(69, 77, 164, 255);
            var shift = HudImage("Shift", bar, "dayinfo_background", top, 32, -32);
            phaseText = HudLabel("Phase", shift, "День 1 / Подготовка", 40, 32, 0, 512, 96);
            timerText = HudLabel("Timer", shift, "", 32, 440, 0, 104, 96, TextAlignmentOptions.Right);
            var inventory = HudImage("Inventory", bar, "handinfo_background", Vector2.one, -64, -32);
            handsText = HudLabel("Hands", inventory, "В руках 0/1", 40, 8, 0, 272, 64);

            var order = HudImage("OrderPanel", root, "orderlist_background", Vector2.one, -55, -128);
            orderPanelObject = order.gameObject;
            HudLabel("Header", order, "Заказ у прилавка", 20, 32, 38, 248, 34, TextAlignmentOptions.Left);
            orderText = HudLabel("Order", order, "", 20, 32, 103, 246, 130, TextAlignmentOptions.TopLeft);
            patienceText = HudLabel("Patience", order, "", 16, 32, 235, 244, 28, TextAlignmentOptions.Left);
            var track = VhsUIFactory.Rect("PatienceTrack", order, left, left, left, new Vector2(32, -282), new Vector2(192, 12));
            DrawTimerStroke(track, Color.white);
            patienceFill = VhsUIFactory.Rect("PatienceFill", track, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, track.sizeDelta);
            patienceFill.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            DrawTimerStroke(patienceFill, VhsUITheme.TextColor);
            orderPanelObject.SetActive(false);

            var help = HudImage("PromptPanel", root, "hotkeyhelp_background", bottom, 0, 52);
            promptText = HudLabel("Prompt", help, "", 32, 16, 1, 744, 39);
            controlsText = HudLabel("Controls", help, "WASD ходьба · Q сброс · ПКМ осмотр · Esc пауза", 36, 16, 0, 744, 72);
            var tutorial = HudImage("TutorialToast", root, "instruction_background", top, 36.5f, -160);
            tutorialPanel = tutorial.gameObject;
            tutorialText = HudLabel("Tutorial", tutorial, "", 36, 14, 24, 548, 120);
            tutorialText.textWrappingMode = TextWrappingModes.Normal;
            tutorialPanel.SetActive(false);
            feedbackText = VhsUIFactory.Text("Feedback", root, "", 24, UiGold, TextAlignmentOptions.Center,
                bottom, bottom, bottom, new Vector2(0, 135), new Vector2(820, 42), true);
            feedbackText.gameObject.SetActive(false);
            var start = HudImage("StartDay", root, "gamestart_button", new Vector2(1, 0), -17, 56);
            startDayButton = start.gameObject.AddComponent<UnityEngine.UI.Button>();
            startDayButton.targetGraphic = start.GetComponent<UnityEngine.UI.Image>();
            startDayButton.targetGraphic.raycastTarget = true;
            HudLabel("Label", start, "Начать смену", 40, 4, 0, 228, 64).color = moneyText.color;
            BindButton(startDayButton, "StartDay");
        }

        private static void DrawTimerStroke(Transform parent, Color color)
        {
            var rect = VhsUIFactory.Rect("Stroke", parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(192, 12));
            var stroke = rect.gameObject.AddComponent<VhsUpgradePath>();
            stroke.raycastTarget = false;
            stroke.color = color;
            stroke.SetPath(new[] { new Vector2(0, 6), new Vector2(192, 6) }, 3.5f);
        }

        private static RectTransform HudImage(string name, Transform parent, string asset, Vector2 anchor, float horizontal, float vertical)
        {
            var sprite = Resources.Load<Sprite>("Art/Hud/" + asset)
                ?? throw new System.InvalidOperationException("Missing HUD sprite: " + asset);
            var rect = VhsUIFactory.Rect(name, parent, anchor, anchor, anchor, new Vector2(horizontal, vertical), sprite.rect.size);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return rect;
        }

        private static TextMeshProUGUI HudLabel(string name, Transform parent, string value, float size, float horizontal,
            float vertical, float width, float height, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var corner = new Vector2(0, 1);
            var rect = VhsUIFactory.Rect(name, parent, corner, corner, corner, new Vector2(horizontal, -vertical), new Vector2(width, height));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = VhsUITheme.MenuFont;
            label.text = value;
            label.color = VhsUITheme.TextColor;
            label.alignment = alignment;
            label.fontSize = label.fontSizeMax = size;
            label.fontSizeMin = size * 0.55f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        public void AuthorPauseMenuInPlace()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play before editing the pause menu.");
            var previous = pausePanel;
            var previousDialog = saveNameDialog;
            UnityEditor.Undo.RecordObject(this, "Update pause menu");
            buttonBindings.RemoveAll(binding => binding.button != null && binding.button.transform.IsChildOf(previous.transform));
            BuildPauseMenu(previous.transform.parent);
            pausePanel.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());
            UnityEditor.Undo.RegisterCreatedObjectUndo(pausePanel, "Create pause menu");
            UnityEditor.Undo.RegisterCreatedObjectUndo(saveNameDialog.gameObject, "Create save dialog");
            if (previousDialog != null) UnityEditor.Undo.DestroyObjectImmediate(previousDialog.gameObject);
            UnityEditor.Undo.DestroyObjectImmediate(previous);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private void BuildPauseMenu(Transform parent)
        {
            Sprite Art(string name) => Resources.Load<Sprite>("Art/Pause/" + name)
                ?? throw new System.InvalidOperationException("Missing pause sprite: " + name);
            var center = Vector2.one * 0.5f;
            pausePanel = VhsUIFactory.Rect("PauseMenu", parent, Vector2.zero, Vector2.one, center, Vector2.zero, Vector2.zero).gameObject;
            pausePanel.SetActive(false);
            pausePanel.AddComponent<UnityEngine.UI.Image>().color = new Color(0.26f, 0.21f, 0.32f, 0.55f);
            var paper = Art("pause_background");
            var card = VhsUIFactory.Rect("Card", pausePanel.transform, center, center, center, Vector2.zero, paper.rect.size);
            card.gameObject.AddComponent<UnityEngine.UI.Image>().sprite = paper;
            pauseCard = card.gameObject;
            HudLabel("Header", card, "Пауза", 64, 0, 12, 896, 104);

            TextMeshProUGUI AddButton(string action, string asset, string caption, float offset, RectTransform container = null)
            {
                bool isClose = container != null;
                var top = new Vector2(0.5f, 1);
                var normal = Art(asset);
                var hover = Art(asset + "_hover");
                var size = normal.rect.size;
                var rect = VhsUIFactory.Rect(action, container ?? card, top, top, top, new Vector2(isClose ? 263 : 0, -offset), size);
                var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
                image.sprite = normal;
                var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
                button.targetGraphic = image;
                button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
                button.spriteState = new UnityEngine.UI.SpriteState
                    { highlightedSprite = hover, pressedSprite = hover, selectedSprite = hover };
                BindButton(button, action);
                var label = HudLabel("Label", rect, caption, isClose ? 40 : 48, 0, 0, isClose ? 320 : size.x, size.y);
                label.color = new Color32(69, 77, 164, 255);
                return label;
            }

            AddButton("Pause", "resume_button", "Продолжить", 160);
            pauseSaveLabel = AddButton("Save", "save_button", "Сохранить", 288);
            AddButton("SaveAs", "save_newslot_button", "Сохранить в новый слот", 416);
            AddButton("PauseSettings", "settings_button", "Настройки", 544);
            AddButton("Menu", "mainmenu_button", "В главное меню", 672);
            var background = Art("settings_background");
            var settings = VhsUIFactory.Rect("Settings", pausePanel.transform, center, center, center, Vector2.zero, background.rect.size);
            pauseSettings = settings.gameObject;
            pauseSettings.SetActive(false);
            pauseSettings.AddComponent<UnityEngine.UI.Image>().sprite = background;
            HudLabel("Header", settings, "Настройки", 64, 4, 10, 896, 108);
            UnityEngine.UI.Slider VolumeRow(string name, string asset, string caption, float offset, out TextMeshProUGUI value)
            {
                var corner = new Vector2(0, 1);
                var sprite = Art(asset);
                var row = VhsUIFactory.Rect(name, settings, corner, corner, corner, new Vector2(68, -offset), sprite.rect.size);
                row.gameObject.AddComponent<UnityEngine.UI.Image>().sprite = sprite;
                HudLabel("Caption", row, caption, 40, 52, 0, 480, 50, TextAlignmentOptions.Left);
                value = HudLabel("Value", row, "100", 36, 624, 0, 108, 50, TextAlignmentOptions.Right);
                return VhsMainMenuController.VolumeBar(row, VhsUITheme.TextColor);
            }
            var music = VolumeRow("Music", "music_back", "Музыка", 161, out var musicValue);
            var sounds = VolumeRow("Sounds", "sounds_back", "Звуки", 321, out var soundsValue);
            pauseSettings.AddComponent<VhsSettingsPanel>().Configure(music, sounds, musicValue, soundsValue);
            AddButton("ClosePauseSettings", "close_button", "Закрыть", 513, settings);
            saveNameDialog = VhsMainMenuController.NameCard(parent, false);
        }

        private void BuildUpgradeMenu(Transform parent)
        {
            upgradePanel = VhsUIFactory.Rect("UpgradeMenu", parent, Vector2.zero, Vector2.one,
                Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            upgradePanel.SetActive(false);
            upgradePanel.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
            upgradeTree = VhsUpgradeTree.Author(upgradePanel.transform, this, config, out upgradeMoneyText, out var close);
            BindButton(close, "CloseUpgrades");
        }

        public void AuthorUpgradeTreeInPlace()
        {
            if (UnityEditor.EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play before editing upgrade UI.");
            var previous = upgradePanel;
            UnityEditor.Undo.RecordObject(this, "Update upgrade menu");
            buttonBindings.RemoveAll(binding => binding.action == "Upgrade" || binding.action == "CloseUpgrades");
            BuildUpgradeMenu(previous.transform.parent);
            upgradePanel.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());
            UnityEditor.Undo.RegisterCreatedObjectUndo(upgradePanel, "Create upgrade menu");
            UnityEditor.Undo.DestroyObjectImmediate(previous);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private static UnityEngine.UI.Image UiBox(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            return VhsUIFactory.Panel(name, parent, color, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, -y), new Vector2(width, height));
        }

        private static TextMeshProUGUI UiLabel(Transform parent, string name, string value, float size,
            float x, float y, float width, float height, Color color, bool bold = false)
        {
            return VhsUIFactory.Text(name, parent, value, size, color, TextAlignmentOptions.MidlineLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), bold);
        }

        private static UnityEngine.UI.Button UiAction(Transform parent, string name, string value, float x, float y,
            float width, float height, Color background, Color foreground, out TextMeshProUGUI label)
        {
            return VhsUIFactory.Button(name, parent, value, background, foreground, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), out label);
        }

        private void BuildShelfBrowser(Transform parent)
        {
            shelfBrowserPanel = VhsUIFactory.Panel("ShelfBrowser", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            var card = VhsUIFactory.Panel("Card", shelfBrowserPanel.transform, UiPaper, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1080, 820));
            shelfBrowserTitle = UiLabel(card.transform, "Title", "Полка", 35, 42, 30, 990, 52, UiCream, true);
            shelfBrowserStatus = UiLabel(card.transform, "Status", "", 21, 42, 92, 990, 52, UiMuted);
            UiLabel(card.transform, "Hint", "Нажмите на кассету, чтобы забрать её. Пустые ячейки затемнены.", 19, 42, 152, 990, 35, UiTeal);
            var slots = VhsUIFactory.Rect("Slots", card.transform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(42, -214), new Vector2(996, 484));
            var grid = slots.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(91, 69);
            grid.spacing = new Vector2(9, 11);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;
            for (int i = 0; i < 60; i++)
            {
                var button = VhsUIFactory.Button("Slot " + i, slots, "", UiSurface, UiCream, Vector2.zero, Vector2.zero,
                    Vector2.one * 0.5f, Vector2.zero, new Vector2(91, 69), out var label);
                label.fontSize = 16;
                label.fontSizeMax = 16;
                BindButton(button, "TakeSlot", i);
                shelfSlotButtons.Add(button);
            }
            BindButton(UiAction(card.transform, "Close", "Готово", 802, 728, 236, 58, UiTeal, UiPaper, out _), "CloseShelf");
            UiLabel(card.transform, "Shortcut", "Shift + E  —  взять ещё с полки     /     Esc  —  закрыть", 18, 42, 734, 740, 48, UiMuted);
            shelfBrowserPanel.SetActive(false);
        }

        public void AuthorResultsInPlace()
        {
            if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play before editing day results.");
            var previous = resultsPanel;
            UnityEditor.Undo.RecordObject(this, "Update day results");
            buttonBindings.RemoveAll(binding => binding.button != null && binding.button.transform.IsChildOf(previous.transform));
            BuildResults(previous.transform.parent);
            resultsPanel.transform.SetSiblingIndex(previous.transform.GetSiblingIndex());
            UnityEditor.Undo.RegisterCreatedObjectUndo(resultsPanel, "Create day results");
            UnityEditor.Undo.DestroyObjectImmediate(previous);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private void BuildResults(Transform parent)
        {
            var center = Vector2.one * 0.5f;
            resultsPanel = VhsUIFactory.Panel("DayResults", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f), Vector2.zero, Vector2.one,
                center, Vector2.zero, Vector2.zero).gameObject;
            var card = HudImage("Card", resultsPanel.transform, "daystats_background", center, 0, 0);
            HudLabel("Header", card, "Итоги дня", 64, 0, 12, 896, 104);
            resultsText = HudLabel("Results", card, string.Empty, 48, 32, 132, 832, 500, TextAlignmentOptions.TopLeft);
            resultsText.enableAutoSizing = false;
            var rect = HudImage("Next", card, "next_button", new Vector2(0.5f, 1), 0, -704);
            var next = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
            next.targetGraphic = rect.GetComponent<UnityEngine.UI.Image>();
            next.targetGraphic.raycastTarget = true;
            var hover = Resources.Load<Sprite>("Art/Hud/next_button_hover");
            next.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            next.spriteState = new UnityEngine.UI.SpriteState
                { highlightedSprite = hover, pressedSprite = hover, selectedSprite = hover };
            HudLabel("Label", rect, "Далее", 64, 0, 0, 384, 96);
            BindButton(next, "Evening");
            resultsPanel.SetActive(false);
        }

        private void BuildDialogue(Transform parent)
        {
            dialoguePanel = VhsUIFactory.Panel("MysteryDialogue", parent, new Color(0.26f, 0.21f, 0.32f, 0.5f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image card = VhsUIFactory.Panel("Card", dialoguePanel.transform, UiPaper,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(1240f, 330f));
            dialogueText = VhsUIFactory.Text("Dialogue", card.transform, string.Empty, 30f, UiCream, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(-80f, -105f), false);
            UnityEngine.UI.Button take = VhsUIFactory.Button("TakeCassette", card.transform, "Взять чужую кассету", UiPurple, UiCream,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 32f), new Vector2(430f, 72f), out _);
            BindButton(take, "ForeignTape");
            dialoguePanel.SetActive(false);
        }

        private void BuildInspect(Transform parent)
        {
            inspectPanel = VhsUIFactory.Panel("CassetteInspect", parent, new Color(0.02f, 0.02f, 0.05f, 0.78f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image card = VhsUIFactory.Panel("Card", inspectPanel.transform, UiPaper,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 820f));
            inspectCover = VhsUIFactory.Panel("Cover", card.transform, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(470f, 310f));
            inspectCover.preserveAspect = true;
            inspectTitle = VhsUIFactory.Text("Title", card.transform, string.Empty, 48f, UiInk, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(-70f, 86f), true);
            inspectDescription = VhsUIFactory.Text("Description", card.transform, string.Empty, 28f, UiInk, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), new Vector2(-110f, -500f), false);
            VhsUIFactory.Text("Hint", card.transform, "Отпустите ПКМ, чтобы закрыть", 21f, UiPurple, TextAlignmentOptions.Center,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(-50f, 45f), false);
            inspectPanel.SetActive(false);
        }

        private void BuildCutscene(Transform parent)
        {
            cutscenePanel = VhsUIFactory.Panel("NightCutscene", parent, new Color(0.01f, 0.015f, 0.025f, 0.99f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image screen = VhsUIFactory.Panel("CRT", cutscenePanel.transform, new Color(0.04f, 0.12f, 0.12f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1540f, 850f));
            VhsUIFactory.Text("REC", screen.transform, "● REC", 28f, new Color32(236, 81, 111, 255), TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(35f, -28f), new Vector2(-80f, -60f), true);
            cutsceneLoreText = VhsUIFactory.Text("Lore", screen.transform, string.Empty, 38f, new Color32(192, 239, 219, 255), TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-220f, -210f), false);
            cutsceneGlitchText = VhsUIFactory.Text("Glitch", screen.transform, "", 75f, UiPink, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-70f, -70f), true);
            cutsceneContinueButton = VhsUIFactory.Button("Continue", screen.transform, "Закончить просмотр", UiPink, UiCream,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(430f, 78f), out _);
            BindButton(cutsceneContinueButton, "FinishNight");
            cutscenePanel.SetActive(false);
        }
        private BoxCollider2D RegisterFootprint(SpriteRenderer renderer, Vector2 worldSize, Vector2 worldOffset)
        {
            var collider = renderer.gameObject.AddComponent<BoxCollider2D>();
            var scale = renderer.transform.lossyScale;
            collider.size = new Vector2(worldSize.x / Mathf.Abs(scale.x), worldSize.y / Mathf.Abs(scale.y));
            collider.offset = new Vector2(worldOffset.x / scale.x, worldOffset.y / scale.y);
            fixtureColliders.Add(collider);
            var group = renderer.gameObject.GetComponent<SortingGroup>();
            if (group == null) group = renderer.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = WorldSortingOrder(renderer.transform.position.y);
            renderer.sortingOrder = 0;
            return collider;
        }
    }
}
#endif
