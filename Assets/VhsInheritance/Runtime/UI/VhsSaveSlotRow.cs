using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed class VhsSaveSlotRow : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI description;
        public void Bind(VhsSaveSlot slot, bool selected, Action<string> select)
        {
            var rowRect = (RectTransform)transform;
            rowRect.sizeDelta = new Vector2(704, 128);
            var element = GetComponent<LayoutElement>();
            if (element != null) element.minHeight = element.preferredHeight = 128;
            title.text = slot.name;
            title.richText = false;
            description.text = slot.isCorrupt ? "Файл недоступен · можно удалить" :
                $"День {slot.day}  ·  ${slot.money}  ·  {VhsNames.Phase(slot.phase)}";
            button.image.color = Color.clear;
            button.image.sprite = null;
            button.image.raycastTarget = true;
            title.font = Resources.Load<TMP_FontAsset>("Fonts/Fet");
            description.font = title.font;
            title.color = VhsUITheme.TextColor;
            description.color = VhsUITheme.TextColor;
            title.enableAutoSizing = false;
            description.enableAutoSizing = false;
            title.fontSize = 39;
            description.fontSize = 27;
            title.rectTransform.anchorMin = new Vector2(0, 1);
            title.rectTransform.anchorMax = new Vector2(0, 1);
            title.rectTransform.pivot = new Vector2(0, 1);
            title.rectTransform.anchoredPosition = new Vector2(28, -10);
            title.rectTransform.sizeDelta = new Vector2(660, 48);
            description.rectTransform.anchorMin = new Vector2(0, 1);
            description.rectTransform.anchorMax = new Vector2(0, 1);
            description.rectTransform.pivot = new Vector2(0, 1);
            description.rectTransform.anchoredPosition = new Vector2(28, -68);
            description.rectTransform.sizeDelta = new Vector2(660, 42);
            var outline = transform.Find("InkOutline");
            if (outline != null) outline.gameObject.SetActive(false);
            var marker = transform.Find("SelectedBack");
            if (marker == null)
            {
                marker = new GameObject("SelectedBack", typeof(RectTransform), typeof(UnityEngine.UI.Image)).transform;
                marker.SetParent(transform, false);
                var markerRect = (RectTransform)marker;
                markerRect.anchorMin = new Vector2(0, 1);
                markerRect.anchorMax = new Vector2(0, 1);
                markerRect.pivot = new Vector2(0, 1);
                markerRect.anchoredPosition = new Vector2(18, -8);
                markerRect.sizeDelta = new Vector2(401, 74);
                marker.SetAsFirstSibling();
            }
            var markerImage = marker.GetComponent<UnityEngine.UI.Image>();
            markerImage.sprite = Resources.Load<Sprite>("Art/MainMenu/save_selected_back");
            markerImage.color = Color.white;
            markerImage.raycastTarget = false;
            marker.gameObject.SetActive(selected);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => select(slot.id));
        }
#if UNITY_EDITOR
        public static VhsSaveSlotRow Author(Transform parent)
        {
            var ink = new Color32(48, 39, 53, 255);
            var button = VhsUIFactory.Button("SaveSlotRow", parent, "", new Color32(221, 204, 231, 255), ink,
                Vector2.zero, Vector2.zero, Vector2.one * 0.5f, Vector2.zero, new Vector2(660, 110), out var unused);
            UnityEngine.Object.DestroyImmediate(unused.gameObject);
            var row = button.gameObject.AddComponent<VhsSaveSlotRow>();
            row.button = button;
            row.title = VhsUIFactory.Text("Name", button.transform, "Название салона", 27, ink, TextAlignmentOptions.MidlineLeft,
                new Vector2(0, 1), Vector2.one, new Vector2(0, 1), new Vector2(24, -14), new Vector2(-48, 40), true);
            row.description = VhsUIFactory.Text("Details", button.transform, "День · Деньги · Фаза", 20, ink, TextAlignmentOptions.MidlineLeft,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(24, 15), new Vector2(-48, 35));
            var layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 110;
            return row;
        }
#endif
    }
}
