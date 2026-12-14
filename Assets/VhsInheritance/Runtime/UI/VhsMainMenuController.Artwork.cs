#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsMainMenuController
    {
        // Coordinates follow the supplied 1920 x 1080 startscreen preview.
        public void AuthorMainMenuArtwork()
        {
            while (mainMenuPanel.transform.childCount > 0)
                DestroyImmediate(mainMenuPanel.transform.GetChild(0).gameObject);
            var rootImage = mainMenuPanel.GetComponent<Image>();
            rootImage.color = Color.clear;
            rootImage.raycastTarget = false;
            var canvas = mainMenuPanel.GetComponentInParent<Canvas>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var background = MenuImage("Background", mainMenuPanel.transform, "startscreen_background",
                0, 0, 1920, 1080);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.pivot = Vector2.one * 0.5f;
            background.rectTransform.anchoredPosition = Vector2.zero;
            background.rectTransform.sizeDelta = Vector2.zero;
            background.preserveAspect = false;

            var composition = VhsUIFactory.Rect("MenuComposition", mainMenuPanel.transform,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1920, 1080));
            var card = VhsUIFactory.Panel("TranslucentCard", composition, new Color(0.82f, 0.81f, 0.78f, 0.58f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -96), new Vector2(1792, 896));
            var border = card.transform.Find("InkOutline");
            if (border != null) DestroyImmediate(border.gameObject);
            card.raycastTarget = false;
            var divider = UiBox("Divider", composition, 960, 132, 1, 824, new Color32(34, 34, 38, 255));
            divider.sprite = VhsSpriteFactory.White();
            divider.type = Image.Type.Simple;
            divider.raycastTarget = false;
            MenuImage("GameName", composition, "game_name", 128, 224, 768, 160);
            MenuImage("HeroCassette", composition, "menu_cassete", 128, 448, 768, 480);
            newGameButton = MenuAction(composition, "NewGame", "newgame_button", "Новая игра", 160);
            continueButton = MenuAction(composition, "Continue", "resume_button", "Продолжить", 320);
            savesButton = MenuAction(composition, "Saves", "saves_button", "Управление сохранениями", 480);
            settingsButton = MenuAction(composition, "Settings", "settings_button", "Настройки", 640);
            exitButton = MenuAction(composition, "Exit", "exit_button", "Выход", 800);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private static Image MenuImage(string name, Transform parent, string spriteName,
            float x, float y, float width, float height)
        {
            var rect = VhsUIFactory.Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Art/MainMenu/" + spriteName);
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Button MenuAction(Transform parent, string name, string spriteName, string caption, float y)
        {
            var image = MenuImage(name, parent, spriteName, 1088, y, 640, 128);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.65f);
            button.colors = colors;
            button.gameObject.AddComponent<VhsHoverScale>();
            var label = VhsUIFactory.Text("Label", image.transform, caption, 46, VhsUITheme.TextColor,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.one * 0.5f,
                new Vector2(name == "Saves" ? 42 : 0, 0), new Vector2(-80, -32));
            label.font = VhsUITheme.MenuFont;
            label.fontStyle = FontStyles.Normal;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return button;
        }
    }
}
#endif
