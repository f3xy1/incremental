using UnityEngine;
using UnityEngine.EventSystems;

namespace VhsInheritance
{
    public sealed class VhsUpgradeNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, UnityEngine.ICanvasRaycastFilter
    {
        [SerializeField] private UpgradeType upgrade;
        [SerializeField] private int targetLevel;
        [SerializeField] private int stageNumber;
        [SerializeField] private int sector;
        [SerializeField] private int branch;
        [SerializeField] private Color sectorColor;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private UnityEngine.UI.Image halo;
        [SerializeField] private UnityEngine.UI.Image rim;
        [SerializeField] private UnityEngine.UI.Image fill;
        [SerializeField] private UnityEngine.UI.Image icon;
        [SerializeField] private Vector2[] connectionPath = new Vector2[0];
        private VhsUpgradeTree tree;
        private bool highlighted;
        private bool owned;
        private bool available;

        public UpgradeType Upgrade => upgrade;
        public int TargetLevel => targetLevel;
        public int StageNumber => stageNumber;
        public int Sector => sector;
        public int Branch => branch;
        public Color SectorColor => sectorColor;
        public UnityEngine.UI.Button Button => button;
        public System.Collections.Generic.IReadOnlyList<Vector2> ConnectionPath => connectionPath;

        public void Initialize(VhsUpgradeTree owner)
        {
            if (tree == owner) return;
            tree = owner;
            button.onClick.AddListener(() => tree.Purchase(this));
        }

        public void Refresh(int currentLevel, int money, UpgradeTrack track, bool canBuy)
        {
            owned = currentLevel >= targetLevel;
            int cost = targetLevel > 0 ? track.CostForNextLevel(targetLevel - 1) : 0;
            available = !owned && currentLevel + 1 == targetLevel;
            button.interactable = canBuy && available && cost >= 0 && money >= cost;
            Paint();
        }

        public void Highlight(bool value) { highlighted = value; Paint(); }

        private void Paint()
        {
            halo.color = new Color(sectorColor.r, sectorColor.g, sectorColor.b, highlighted ? 0.24f : available ? 0.09f : 0);
            rim.color = highlighted || owned || available ? sectorColor : Color.Lerp(sectorColor, new Color32(207, 201, 213, 255), 0.72f);
            fill.color = owned ? sectorColor : new Color32(247, 243, 236, 255);
            icon.color = owned ? new Color32(255, 250, 239, 255) : available || highlighted ? sectorColor : new Color32(168, 157, 177, 255);
        }

        public void OnPointerEnter(PointerEventData data) => tree?.ShowDetails(this);
        public void OnPointerExit(PointerEventData data) => tree?.HideDetails(this);
        public void OnSelect(BaseEventData data) => tree?.ShowDetails(this);
        public void OnDeselect(BaseEventData data) => tree?.HideDetails(this);
        public bool IsRaycastLocationValid(Vector2 point, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, point, eventCamera, out var local);
            return local.sqrMagnitude <= 39 * 39;
        }

#if UNITY_EDITOR
        public void Configure(UpgradeType type, int level, int number, int sectorIndex, int branchIndex, Color color,
            UnityEngine.UI.Button nodeButton, UnityEngine.UI.Image nodeHalo, UnityEngine.UI.Image nodeRim,
            UnityEngine.UI.Image nodeFill, UnityEngine.UI.Image nodeIcon)
        {
            upgrade = type; targetLevel = level; stageNumber = number; sector = sectorIndex; branch = branchIndex;
            sectorColor = color; button = nodeButton; halo = nodeHalo; rim = nodeRim;
            fill = nodeFill; icon = nodeIcon;
        }

        public void AuthorConnectionPath(Vector2[] route)
        {
            UnityEditor.Undo.RecordObject(this, "Update upgrade connection route");
            connectionPath = route;
            var oldState = transform.Find("State");
            if (oldState != null) UnityEditor.Undo.DestroyObjectImmediate(oldState.gameObject);
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
