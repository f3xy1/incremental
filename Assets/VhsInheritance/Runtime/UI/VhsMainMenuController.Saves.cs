#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsMainMenuController
    {
        public void AuthorSaveManagementArtwork(Transform parent)
        {
            if (saveManagementPanel != null) DestroyImmediate(saveManagementPanel);
            if (deleteConfirmation != null) DestroyImmediate(deleteConfirmation);

            var root = VhsUIFactory.Rect("SaveManagement", parent, Vector2.zero, Vector2.one,
                Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            saveManagementPanel = root.gameObject;
            saveManagementPanel.AddComponent<Image>().color = Color.white;
            var composition = VhsUIFactory.Rect("SaveComposition", root, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(1920, 1080));
            SaveImage("Background", composition, "saves_background", 0, 0, 1920, 1080, false);
            SaveImage("Notebook", composition, "saves_background_upper", 64, 64, 1792, 961, false);

            SaveText(composition, "Title", "Ваши видеосалоны", 52, 128, 61, 720, 72, TextAlignmentOptions.MidlineLeft);
            SaveText(composition, "Hint", "Выберите сохранение, которое хотите продолжить", 23, 128, 163, 780, 42, TextAlignmentOptions.MidlineLeft);

            var viewport = SaveRect("SaveListViewport", composition, 128, 253, 704, 650);
            var viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1, 1, 1, 0.01f);
            viewportImage.sprite = VhsSpriteFactory.White();
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            saveListContent = VhsUIFactory.Rect("Content", viewport, new Vector2(0, 1), Vector2.one,
                new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            var layout = saveListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 0;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            saveListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55;
            scroll.viewport = viewport;
            scroll.content = saveListContent;

            SaveText(composition, "SelectedHint", "Выберите сохранение", 28, 1024, 282, 700, 52, TextAlignmentOptions.MidlineLeft);
            saveInfoText = SaveText(composition, "Details", "Выберите сохранение", 30, 1024, 350, 760, 300, TextAlignmentOptions.TopLeft);
            saveInfoText.lineSpacing = -6;
            browserRename = SaveButton(composition, "Rename", "saves_namechange_button", "saves_namechange_button_hover", "Переименовать", 1440, 675, 288, 64);
            browserContinue = SaveButton(composition, "Continue", "saves_resume_button", "saves_resume_button_hover", "Продолжить", 1024, 768, 288, 64);
            browserDelete = SaveButton(composition, "Delete", "saves_delete_button", "saves_delete_button_hover", "Удалить", 1312, 768, 288, 64);
            browserClose = SaveButton(composition, "Close", "saves_back_button", "saves_back_button_hover", "Назад", 0, 928, 383, 64);
            browserNew = SaveButton(composition, "NewSlot", "saves_newgame_button", "saves_newgame_button_hover", "Новая игра", 1537, 928, 383, 64);

            if (nameDialog != null) DestroyImmediate(nameDialog.gameObject);
            if (renameDialog != null) DestroyImmediate(renameDialog.gameObject);
            nameDialog = NameCard(parent, false);
            renameDialog = NameCard(parent, true);
            var card = DialogCard(parent, "DeleteConfirmation", "delete", "Удалить", out deleteConfirm, out deleteCancel);
            deleteConfirmation = card.parent.gameObject;
            deleteInfoText = SaveText(card, "Question", "Удалить сохранение?", 40, 24, 48, 528, 80, TextAlignmentOptions.Center);
            deleteInfoText.enableAutoSizing = true;
            deleteInfoText.fontSizeMin = 18;
            SaveText(card, "Warning", "Прогресс этого салона будет\nудален", 40, 16, 135, 544, 104, TextAlignmentOptions.Center);
            saveManagementPanel.SetActive(false);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private static RectTransform DialogCard(Transform parent, string name, string art, string caption,
            out Button confirm, out Button cancel)
        {
            var overlay = VhsUIFactory.Panel(name, parent, new Color(0, 0, 0, 0.72f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            overlay.gameObject.SetActive(false);
            var center = Vector2.one * 0.5f;
            var card = VhsUIFactory.Rect("Card", overlay.transform, center, center, center, Vector2.zero, new Vector2(585, 589));
            SaveImage("Paper", card, "saves_" + art + "_background", 0, 0, 585, 589, false);
            bool newGame = art == "newgame";
            if (!newGame) SaveImage("Pin", card, "saves_" + art + "_pin", 268, 4, 40, 40, false);
            string accept = newGame ? "saves_newgameconfirm" : "saves_confirmnamechange";
            string dismiss = newGame ? "saves_newgamecancel" : "saves_cancelnamechange";
            confirm = SaveButton(card, "Confirm", accept, accept + "_hover", caption, 32, 356, 224, 64, 37);
            cancel = SaveButton(card, "Cancel", dismiss, dismiss + "_hover", "Отмена", 320, 354, 224, 64, 37);
            return card;
        }

        internal static VhsNameDialog NameCard(Transform parent, bool rename)
        {
            var card = DialogCard(parent, rename ? "RenameDialog" : "SaveNameDialog", rename ? "namechange" : "newgame",
                "Готово", out var confirm, out var cancel);
            var title = SaveText(card, "Title", "", 40, 16, 56, 544, 64, TextAlignmentOptions.Center);
            var field = SaveRect("NameInput", card, 24, 168, 528, 80);
            var target = field.gameObject.AddComponent<Image>();
            target.color = Color.clear;
            var area = SaveRect("TextArea", field, 0, 0, 528, 80);
            area.gameObject.AddComponent<RectMask2D>();
            var hint = SaveText(area, "Placeholder", rename ? "/Новое название..." : "/Название салона...",
                40, 0, 0, 528, 80, TextAlignmentOptions.Center);
            var text = SaveText(area, "Text", "", 40, 0, 0, 528, 80, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = false;
            var input = field.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.targetGraphic = target;
            input.characterLimit = 40;
            input.richText = false;
            input.lineType = TMP_InputField.LineType.SingleLine;
            var error = SaveText(card, "Error", "", 24, 24, 250, 528, 98, TextAlignmentOptions.Center);
            error.overflowMode = TextOverflowModes.Ellipsis;
            return VhsNameDialog.AuthorMenu(card.parent.gameObject, title, input, error, confirm, cancel);
        }

        private static RectTransform SaveRect(string name, Transform parent, float x, float y, float width, float height)
        {
            return VhsUIFactory.Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, -y), new Vector2(width, height));
        }

        private static Image SaveImage(string name, Transform parent, string spriteName, float x, float y,
            float width, float height, bool raycast)
        {
            var image = SaveRect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Art/MainMenu/" + spriteName);
            image.color = Color.white;
            image.preserveAspect = false;
            image.raycastTarget = raycast;
            return image;
        }

        private static TextMeshProUGUI SaveText(Transform parent, string name, string value, float size,
            float x, float y, float width, float height, TextAlignmentOptions alignment)
        {
            var text = SaveRect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = VhsUITheme.MenuFont;
            text.text = value;
            text.fontSize = size;
            text.fontSizeMin = size;
            text.fontSizeMax = size;
            text.enableAutoSizing = false;
            text.color = VhsUITheme.TextColor;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button SaveButton(Transform parent, string name, string spriteName, string hoverName,
            string caption, float x, float y, float width, float height, float fontSize = 31)
        {
            var image = SaveImage(name, parent, spriteName, x, y, width, height, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            var state = button.spriteState;
            state.highlightedSprite = Resources.Load<Sprite>("Art/MainMenu/" + hoverName);
            state.selectedSprite = state.highlightedSprite;
            state.pressedSprite = state.highlightedSprite;
            button.spriteState = state;
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.pressedColor = colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1, 1, 1, 0.45f);
            button.colors = colors;
            var label = SaveText(image.transform, "Label", caption, fontSize, 0, 0, width, height, TextAlignmentOptions.Center);
            label.raycastTarget = false;
            return button;
        }
    }
}
#endif
