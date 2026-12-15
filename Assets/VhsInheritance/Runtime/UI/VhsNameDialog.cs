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

#endif
    }
}
