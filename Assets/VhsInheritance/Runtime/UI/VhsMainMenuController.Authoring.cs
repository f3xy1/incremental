#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsMainMenuController
    {
        private static readonly Color UiInk = new Color32(48, 39, 53, 255);
        private static readonly Color UiCream = new Color32(48, 39, 53, 255);
        private static readonly Color UiTeal = new Color32(88, 74, 108, 255);
        private static readonly Color UiPink = new Color32(203, 130, 127, 255);
        private static readonly Color UiGold = new Color32(113, 75, 82, 255);
        private static readonly Color UiSurface = new Color32(221, 204, 231, 255);
        private static readonly Color UiPaper = new Color32(255, 242, 204, 255);
        private static readonly Color UiMuted = new Color32(109, 92, 115, 255);

        public void AuthorScene(VhsSaveSlotRow prefab)
        {
            rowPrefab = prefab;
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(98, 83, 119, 255);
            var ui = new GameObject("Main Menu UI").transform;
            var canvas = VhsUIFactory.CreateCanvas(ui);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            BuildMainMenu(canvas.transform);
            nameDialog = VhsNameDialog.Author(canvas.transform);
        }

        private void BuildSaveManagement(Transform parent)
        {
            saveManagementPanel = VhsUIFactory.Panel("SaveManagement", parent, new Color(0.26f, 0.21f, 0.32f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            var card = VhsUIFactory.Panel("Card", saveManagementPanel.transform, UiPaper,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1500, 850));
            UiLabel(card.transform, "Title", "Ваши видеосалоны", 42, 48, 30, 1404, 62, UiInk, true);
            UiLabel(card.transform, "Hint", "Выберите сохранение, которое хотите продолжить", 23, 48, 99, 1404, 45, UiMuted);
            var scrollPanel = UiBox("SaveList", card.transform, 48, 175, 685, 515, UiPaper);
            var scroll = scrollPanel.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;
            var viewport = VhsUIFactory.Rect("Viewport", scroll.transform, Vector2.zero, Vector2.one,
                Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            var maskImage = viewport.gameObject.AddComponent<Image>();
            maskImage.sprite = VhsSpriteFactory.White();
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            saveListContent = VhsUIFactory.Rect("Content", viewport, new Vector2(0, 1), Vector2.one,
                new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 0));
            var layout = saveListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.padding = new RectOffset(2, 18, 2, 2);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            saveListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = saveListContent;
            var details = UiBox("SelectedSave", card.transform, 775, 175, 677, 515, UiSurface);
            saveInfoText = UiLabel(details.transform, "Details", "Выберите салон из списка", 25, 28, 25, 620, 320, UiInk);
            saveInfoText.alignment = TextAlignmentOptions.TopLeft;
            browserContinue = UiAction(details.transform, "Continue", "Продолжить", 28, 414, 295, 66, UiPink, UiInk, out _);
            browserRename = UiAction(details.transform, "Rename", "Переименовать", 350, 343, 299, 58, UiPaper, UiInk, out _);
            browserDelete = UiAction(details.transform, "Delete", "Удалить", 350, 414, 299, 66, UiPaper, UiInk, out _);
            browserNew = UiAction(card.transform, "NewSlot", "Новая игра", 48, 738, 360, 66, UiPink, UiInk, out _);
            browserClose = UiAction(card.transform, "Close", "Назад", 1110, 738, 342, 66, UiTeal, UiPaper, out _);
            UiLabel(card.transform, "ScrollHint", "Колесо мыши — прокрутка списка", 20, 448, 744, 635, 54, UiMuted);
            deleteConfirmation = VhsUIFactory.Panel("DeleteConfirmation", parent, new Color(0.26f, 0.21f, 0.32f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            var confirmCard = VhsUIFactory.Panel("Card", deleteConfirmation.transform, UiPaper,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(850, 420));
            deleteInfoText = UiLabel(confirmCard.transform, "Question", "Удалить сохранение?", 31, 45, 50, 760, 160, UiInk, true);
            deleteConfirm = UiAction(confirmCard.transform, "Delete", "Удалить", 45, 288, 360, 68, UiPink, UiInk, out _);
            deleteCancel = UiAction(confirmCard.transform, "Cancel", "Отмена", 445, 288, 360, 68, UiSurface, UiInk, out _);
            deleteConfirmation.SetActive(false);
            saveManagementPanel.SetActive(false);
        }

        private void BuildMainMenu(Transform parent)
        {
            mainMenuPanel = VhsUIFactory.Panel("MainMenu", parent, new Color(0.32f, 0.26f, 0.37f, 0.45f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero).gameObject;
            var card = VhsUIFactory.Panel("MenuCard", mainMenuPanel.transform, UiPaper,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1420, 890));
            UiLabel(card.transform, "Edition", "1994  /  ВАША НОВАЯ СМЕНА", 18, 70, 50, 630, 30, UiTeal, true);
            UiLabel(card.transform, "Title", "ВИДЕОСАЛОН\nНАСЛЕДСТВО", 64, 70, 118, 650, 176, UiCream, true);
            UiLabel(card.transform, "Subtitle", "Днём — кассеты, посетители и маленький бизнес.\nНочью — записи, которых никто не оставлял.", 25, 74, 323, 590, 95, UiMuted);
            var cassette = UiBox("HeroCassette", card.transform, 105, 455, 460, 275, Color.white);
            cassette.sprite = VhsSpriteFactory.Cassette(CassetteGenre.Comedy);
            cassette.type = UnityEngine.UI.Image.Type.Simple;
            cassette.preserveAspect = true;
            cassette.raycastTarget = false;
            UiLabel(card.transform, "Story", "У каждой записи есть своя история.", 22, 74, 746, 630, 45, UiGold);
            UiBox("Divider", card.transform, 744, 75, 2, 720, new Color32(179, 157, 190, 255)).raycastTarget = false;
            UiLabel(card.transform, "MenuTitle", "Открыть салон", 34, 822, 122, 500, 56, UiCream, true);
            UiLabel(card.transform, "MenuCaption", "Восемь минут до конца дневной смены", 19, 822, 186, 500, 43, UiMuted);
            RectTransform actions = VhsUIFactory.Rect("Actions", card.transform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(822, -275), new Vector2(505, 440));
            var layout = actions.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 17;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            UnityEngine.UI.Button Action(string name, string label, Color color, Color textColor)
            {
                var button = VhsUIFactory.Button(name, actions, label, color, textColor, Vector2.zero, Vector2.zero,
                    Vector2.one * 0.5f, Vector2.zero, new Vector2(505, 70), out var text);
                text.fontSize = 25;
                text.fontSizeMax = 25;
                button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 70;
                return button;
            }
            newGameButton = Action("NewGame", "Новая игра", UiPink, UiInk);
            continueButton = Action("Continue", "Продолжить", UiSurface, UiCream);

            savesButton = Action("Saves", "Управление сохранениями", UiSurface, UiCream);
            settingsButton = Action("Settings", "Настройки", UiSurface, UiCream);
            exitButton = Action("Exit", "Выход", UiSurface, UiMuted);
            UiLabel(card.transform, "Controls", "WASD  движение   /   E  действие   /   ПКМ  осмотр", 17, 822, 752, 510, 54, UiMuted);
            BuildSaveManagement(parent);
            BuildSettings(parent);
        }

        private void BuildSettings(Transform parent)
        {
            settingsPanel = VhsUIFactory.Panel("Settings", parent, new Color(0.26f, 0.21f, 0.32f, 0.55f), Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            UnityEngine.UI.Image card = VhsUIFactory.Panel("Card", settingsPanel.transform, UiPaper,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 420f));
            VhsUIFactory.Text("Header", card.transform, "НАСТРОЙКИ", 42f, UiCream, TextAlignmentOptions.Center,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -35f), new Vector2(-40f, 70f), true);
            VhsUIFactory.Text("Placeholder", card.transform, "Заглушка прототипа.\nГромкость и графические опции появятся позже.", 27f, UiTeal, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(-70f, -130f), false);
            UnityEngine.UI.Button close = VhsUIFactory.Button("Close", card.transform, "Назад", UiPink, UiCream,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(300f, 76f), out _);
            settingsClose = close;
            settingsPanel.SetActive(false);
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
    }
}
#endif
