using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed class VhsNameDialog : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI error;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button confirm;
        [SerializeField] private Button cancel;
        private Action<string> submit;
        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            confirm.onClick.AddListener(Confirm);
            cancel.onClick.AddListener(Close);
            input.onSubmit.AddListener(_ => Confirm());
            if (input.placeholder != null)
            {
                input.customCaretColor = true;
                input.onValueChanged.AddListener(UpdateCaret);
                UpdateCaret(input.text);
            }
        }

        private void UpdateCaret(string value) => input.caretColor =
            string.IsNullOrEmpty(value) ? Color.clear : input.textComponent.color;

        public void Open(string heading, string initialName, Action<string> action)
        {
            submit = action;
            title.text = heading;
            input.text = initialName;
            error.text = "";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            input.Select();
            input.ActivateInputField();
        }

        public void Close() { gameObject.SetActive(false); submit = null; }
        private void Confirm()
        {
            if (string.IsNullOrWhiteSpace(input.text)) { error.text = "Введите название салона"; return; }
            try { var action = submit; action?.Invoke(input.text.Trim()); Close(); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { error.text = "Не удалось сохранить: " + e.Message; }
        }

#if UNITY_EDITOR
        public static VhsNameDialog AuthorMenu(GameObject panel, TextMeshProUGUI heading, TMP_InputField field,
            TextMeshProUGUI message, Button accept, Button dismiss)
        {
            var dialog = panel.AddComponent<VhsNameDialog>();
            dialog.title = heading;
            dialog.input = field;
            dialog.error = message;
            dialog.confirm = accept;
            dialog.cancel = dismiss;
            return dialog;
        }

        public static VhsNameDialog Author(Transform parent)
        {
            var cream = new Color32(255, 242, 204, 255);
            var ink = new Color32(48, 39, 53, 255);
            var lavender = new Color32(221, 204, 231, 255);
            var panel = VhsUIFactory.Panel("SaveNameDialog", parent, new Color(0.26f, 0.21f, 0.32f, 0.65f),
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            var dialog = panel.gameObject.AddComponent<VhsNameDialog>();
            var card = VhsUIFactory.Panel("Card", panel.transform, cream, Vector2.one * 0.5f, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.zero, new Vector2(850, 460));
            dialog.title = VhsUIFactory.Text("Title", card.transform, "Название салона", 36, ink, TextAlignmentOptions.Center,
                new Vector2(0, 1), Vector2.one, new Vector2(0.5f, 1), new Vector2(0, -38), new Vector2(-70, 65), true);
            var field = VhsUIFactory.Panel("NameInput", card.transform, lavender, Vector2.one * 0.5f, Vector2.one * 0.5f,
                Vector2.one * 0.5f, new Vector2(0, 8), new Vector2(730, 80));
            dialog.input = field.gameObject.AddComponent<TMP_InputField>();
            var area = VhsUIFactory.Rect("TextArea", field.transform, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, new Vector2(-32, -18));
            area.gameObject.AddComponent<RectMask2D>();
            var text = VhsUIFactory.Text("Text", area, "", 28, ink, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            text.enableAutoSizing = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            dialog.input.textViewport = area;
            dialog.input.textComponent = text;
            dialog.input.targetGraphic = field;
            dialog.input.characterLimit = 40;
            dialog.input.lineType = TMP_InputField.LineType.SingleLine;
            dialog.error = VhsUIFactory.Text("Error", card.transform, "", 19, ink, TextAlignmentOptions.Center,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0, -65), new Vector2(730, 40));
            dialog.confirm = VhsUIFactory.Button("Confirm", card.transform, "Готово", new Color32(203, 130, 127, 255), ink,
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(60, 50), new Vector2(350, 68), out _);
            dialog.cancel = VhsUIFactory.Button("Cancel", card.transform, "Отмена", lavender, ink,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-60, 50), new Vector2(330, 68), out _);
            panel.gameObject.SetActive(false);
            return dialog;
        }
#endif
    }
}
