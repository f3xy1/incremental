using UnityEngine;
using UnityEngine.EventSystems;

namespace VhsInheritance
{
    public sealed class VhsHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.035f;
        private Vector3 baseScale;
        private bool hovered;

        private void Awake() => baseScale = transform.localScale;
        public void OnPointerEnter(PointerEventData eventData) { hovered = true; Apply(); }
        public void OnPointerExit(PointerEventData eventData) { hovered = false; Apply(); }
        public void OnSelect(BaseEventData eventData) { hovered = true; Apply(); }
        public void OnDeselect(BaseEventData eventData) { hovered = false; Apply(); }
        private void Apply() => transform.localScale = baseScale * (hovered ? hoverScale : 1f);
    }
}
