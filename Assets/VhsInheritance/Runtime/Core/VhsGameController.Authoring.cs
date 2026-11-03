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
            saveNameDialog = VhsNameDialog.Author(canvas.transform);
            hudRoot.SetActive(true);
            moneyText.text = "$0";
            phaseText.text = "День 1 · Утро";
            handsText.text = "В руках: 0/1";
            orderText.text = "Здесь появится заказ посетителя";
            promptText.text = "Перед сменой можно купить улучшения у стойки";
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

            SpriteRenderer background = CreateSpriteObject("Salon Background", VhsSpriteFactory.Background(), Vector3.zero, -100, worldRoot);
            background.transform.localScale = Vector3.one;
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
            nightTintRenderer.transform.localScale = new Vector3(10.2f, 5.7f, 1f);
            nightTintRenderer.color = new Color(0.03f, 0.04f, 0.13f, 0f);

            SpriteRenderer vignette = CreateSpriteObject("Painted Vignette", VhsSpriteFactory.Vignette(), Vector3.zero, 790, worldRoot);
            vignette.color = Color.white;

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
            televisionPoint = CreatePoint("Television Interaction", new Vector2(2.8f, -2.6f));
            televisionPoint.SetParent(television.transform, true);
            televisionScreen = CreatePoint("Screen Zoom Target", new Vector2(2.95f, -2.1f));
            televisionScreen.SetParent(television.transform, true);
            RegisterFootprint(television, new Vector2(1.85f, 0.5f), new Vector2(0f, 0.11f));
            interactions.Add(new InteractionTarget { kind = InteractionKind.Television, point = televisionPoint });

            SpriteRenderer door = CreateSpriteObject("Service Door", VhsSpriteFactory.Fixture(VhsFixtureKind.Door), new Vector3(0f, -4.48f, 0f), 62, worldRoot);
            AddFixtureShadow(door.transform, new Vector3(0f, -0.05f, 0f), new Vector3(1.25f, 0.7f, 1f), 60);
            doorPoint = CreatePoint("Door Interaction", new Vector2(0f, -3.82f));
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
            SpriteRenderer assistantShadow = CreateSpriteObject("Shadow", VhsSpriteFactory.Shadow(), new Vector3(0f, 0.08f, 0f), 78, assistantObject.transform);
            assistantShadow.color = Color.white;
            assistantDepthGroup = assistantObject.AddComponent<SortingGroup>();
            assistantRenderer = assistantObject.AddComponent<SpriteRenderer>();
            assistantRenderer.sprite = VhsSpriteFactory.Assistant();
            assistantRenderer.sortingOrder = 99;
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

        private void BuildHud(Transform parent)
        {
            RectTransform root = VhsUIFactory.Rect("HUD", parent, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            hudRoot = root.gameObject;
            UnityEngine.UI.Image bar = VhsUIFactory.Panel("TopBar", root, new Color(0, 0, 0, 0),
                new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 106));
            topBarObject = bar.gameObject;
            var wallet = UiBox("Wallet", bar.transform, 24, 20, 232, 74, UiSurface);
            UiLabel(wallet.transform, "Caption", "КАССА САЛОНА", 15, 18, 9, 196, 22, UiMuted);
            moneyText = UiLabel(wallet.transform, "Money", "$0", 31, 18, 31, 196, 35, UiGold, true);
            var shift = VhsUIFactory.Panel("Shift", bar.transform, UiSurface, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(640, 74));
            phaseText = UiLabel(shift.transform, "Phase", "", 22, 22, 9, 460, 56, UiCream, true);
            timerText = UiLabel(shift.transform, "Timer", "", 32, 502, 9, 120, 56, UiTeal, true);
            var inventory = VhsUIFactory.Panel("Inventory", bar.transform, UiSurface, Vector2.one, Vector2.one, Vector2.one,
                new Vector2(-24, -20), new Vector2(326, 74));
            handsText = UiLabel(inventory.transform, "Hands", "", 20, 20, 9, 172, 56, UiCream, true);
            inventoryIcons = new UnityEngine.UI.Image[4];
            for (int i = 0; i < 4; i++)
            {
                var icon = UiBox("Held " + i, inventory.transform, 195 + i * 28, 22, 24, 30, UiMuted);
                icon.sprite = VhsSpriteFactory.Cassette(CassetteGenre.Action);
                icon.type = UnityEngine.UI.Image.Type.Simple;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                inventoryIcons[i] = icon;
            }
            var order = VhsUIFactory.Panel("OrderPanel", root, UiSurface, Vector2.one, Vector2.one, Vector2.one,
                new Vector2(-24, -120), new Vector2(320, 306));
            orderPanelObject = order.gameObject;
            UiLabel(order.transform, "Header", "ЗАКАЗ У ПРИЛАВКА", 17, 22, 19, 276, 30, UiTeal, true);
            orderText = UiLabel(order.transform, "Order", "", 23, 22, 61, 276, 167, UiCream);
            patienceText = UiLabel(order.transform, "Patience", "", 16, 22, 237, 276, 30, UiMuted);
            var track = UiBox("PatienceTrack", order.transform, 22, 280, 276, 5, new Color32(191, 172, 204, 255));
            patienceFill = VhsUIFactory.Panel("PatienceFill", track.transform, UiTeal, Vector2.zero, Vector2.one,
                Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            patienceFill.type = UnityEngine.UI.Image.Type.Filled;
            patienceFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            patienceFill.fillOrigin = 0;
            patienceFill.raycastTarget = false;
            var prompt = VhsUIFactory.Panel("PromptPanel", root, UiSurface,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(900, 58));
            promptText = VhsUIFactory.Text("Prompt", prompt.transform, "", 23, UiCream, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, new Vector2(-28, -8));
            tutorialPanel = VhsUIFactory.Panel("TutorialToast", root, UiPaper, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(770, 68)).gameObject;
            tutorialText = VhsUIFactory.Text("Tutorial", tutorialPanel.transform, "", 23, UiInk, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, new Vector2(-38, -12), true);
            tutorialPanel.SetActive(false);
            feedbackText = VhsUIFactory.Text("Feedback", root, "", 24, UiGold, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(820, 42), true);
            feedbackText.gameObject.SetActive(false);
            UiLabel(root, "Controls", "WASD ходьба · Q сброс · ПКМ осмотр · Esc пауза", 17, 24, 1040, 475, 26, UiPaper);
            startDayButton = VhsUIFactory.Button("StartDay", root, "Начать смену", UiPink, UiInk,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 22), new Vector2(290, 58), out _);
            BindButton(startDayButton, "StartDay");
        }

        private UnityEngine.UI.Button MenuButton(Transform parent, string label, float y, Color color, out TextMeshProUGUI text)
        {
            return VhsUIFactory.Button(label.Replace(" ", string.Empty) + "Button", parent, label, color, color == UiTeal ? UiPaper : UiInk,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, 78f), out text);
        }

        private void BuildPauseMenu(Transform parent)
        {
            pausePanel = VhsUIFactory.Panel("PauseMenu", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image card = VhsUIFactory.Panel("Card", pausePanel.transform, UiPaper,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 650f));
            VhsUIFactory.Text("Header", card.transform, "ПАУЗА", 46f, UiCream, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(-40f, 80f), true);
            UnityEngine.UI.Button resume = MenuButton(card.transform, "Продолжить", -155f, UiTeal, out _);
            BindButton(resume, "Pause");
            UnityEngine.UI.Button saveButton = MenuButton(card.transform, "Сохранить", -260f, UiPurple, out _);
            BindButton(saveButton, "Save");
            UnityEngine.UI.Button menu = MenuButton(card.transform, "В главное меню", -470f, UiPink, out _);
            BindButton(menu, "Menu");
            var saveAs = MenuButton(card.transform, "Сохранить в новый слот", -365f, UiPurple, out _);
            BindButton(saveAs, "SaveAs");
            pausePanel.SetActive(false);
        }

        private void BuildUpgradeMenu(Transform parent)
        {
            upgradePanel = VhsUIFactory.Panel("UpgradeMenu", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            var card = VhsUIFactory.Panel("Card", upgradePanel.transform, UiPaper, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1580, 950));
            UiLabel(card.transform, "Caption", "УТРЕННЯЯ ПОДГОТОВКА", 17, 48, 26, 650, 28, UiTeal, true);
            UiLabel(card.transform, "Header", "Сделайте салон своим", 39, 48, 66, 940, 54, UiCream, true);
            upgradeMoneyText = UiLabel(card.transform, "Money", "$0", 34, 1250, 51, 275, 62, UiGold, true);
            upgradeMoneyText.alignment = TextAlignmentOptions.MidlineRight;
            RectTransform gridRect = VhsUIFactory.Rect("UpgradeGrid", card.transform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(48, -148), new Vector2(1484, 700));
            var grid = gridRect.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(730, 124);
            grid.spacing = new Vector2(24, 16);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            for (int i = 0; i < 10; i++)
            {
                UpgradeType type = (UpgradeType)i;
                UpgradeTrack track = config.GetTrack(type);
                var row = VhsUIFactory.Panel(type + "Row", gridRect, UiSurface, Vector2.zero, Vector2.zero,
                    Vector2.one * 0.5f, Vector2.zero, new Vector2(730, 124));
                var tile = UiBox("IconTile", row.transform, 18, 24, 70, 76, new Color32(194, 171, 211, 255));
                var icon = UiBox("Icon", tile.transform, 12, 13, 46, 46, track.iconColor);
                icon.sprite = VhsVectorArt.UpgradeIcon(type);
                icon.type = UnityEngine.UI.Image.Type.Simple;
                icon.raycastTarget = false;
                var title = UiLabel(row.transform, "Title", track.title, 23, 108, 16, 425, 32, UiCream, true);
                var level = UiLabel(row.transform, "Level", "", 17, 108, 49, 425, 28, UiMuted);
                var effect = UiLabel(row.transform, "Effect", "", 19, 108, 81, 425, 27, UiTeal);
                var buy = UiAction(row.transform, "Buy", "$0", 550, 32, 160, 58, UiPink, UiInk, out var buyLabel);
                BindButton(buy, "Upgrade", (int)type);
                var authored = new UpgradeRowUI { type = type, icon = icon, title = title, level = level, effect = effect, buyButton = buy, buyLabel = buyLabel };
                authoredUpgradeRows.Add(authored);
            }
            UiLabel(card.transform, "Hint", "Покупки доступны утром. E или Esc — вернуться в салон.", 20, 48, 858, 1070, 46, UiMuted);
            BindButton(UiAction(card.transform, "Close", "Вернуться в салон", 1240, 855, 292, 58, UiTeal, UiPaper, out _), "CloseUpgrades");
            upgradePanel.SetActive(false);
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

        private void BuildResults(Transform parent)
        {
            resultsPanel = VhsUIFactory.Panel("DayResults", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image card = VhsUIFactory.Panel("Card", resultsPanel.transform, UiPaper,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(850f, 650f));
            VhsUIFactory.Text("Header", card.transform, "ИТОГИ ДНЯ", 48f, UiCream, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(-40f, 80f), true);
            resultsText = VhsUIFactory.Text("Results", card.transform, string.Empty, 31f, UiCream, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(-130f, -190f), false);
            UnityEngine.UI.Button next = VhsUIFactory.Button("Next", card.transform, "Далее", UiPink, UiCream,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f), new Vector2(330f, 82f), out _);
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
            group.sortingOrder = 100 - Mathf.RoundToInt(renderer.transform.position.y * 10);
            renderer.sortingOrder = 0;
            return collider;
        }
    }
}
#endif
