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
            title.text = slot.name;
            title.richText = false;
            description.text = slot.isCorrupt ? "Файл недоступен · можно удалить" :
                $"День {slot.day}  ·  ${slot.money}  ·  {VhsNames.Phase(slot.phase)}";
            button.image.color = selected ? new Color32(203, 130, 127, 255) : new Color32(221, 204, 231, 255);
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
