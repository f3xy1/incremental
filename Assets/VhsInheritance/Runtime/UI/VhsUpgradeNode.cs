using UnityEngine;
using UnityEngine.EventSystems;

namespace VhsInheritance
{
    public sealed class VhsUpgradeNode : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private UpgradeType upgrade;
        [SerializeField] private int targetLevel;
        [SerializeField] private int stageNumber;
        [SerializeField] private int sector;
        [SerializeField] private Color sectorColor;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private GameObject lockedOverlay;
        [SerializeField] private Vector2[] connectionPath = new Vector2[0];
        private VhsUpgradeTree tree;

        public UpgradeType Upgrade => upgrade;
        public int TargetLevel => targetLevel;
        public int StageNumber => stageNumber;
        public int Sector => sector;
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
            bool owned = currentLevel >= targetLevel;
            int cost = targetLevel > 0 ? track.CostForNextLevel(targetLevel - 1) : 0;
            bool available = !owned && currentLevel + 1 == targetLevel;
            button.interactable = canBuy && available && cost >= 0 && money >= cost;
            lockedOverlay.SetActive(!owned);
        }

        public void OnPointerEnter(PointerEventData data) => tree?.ShowDetails(this);
        public void OnPointerExit(PointerEventData data) => tree?.HideDetails(this);
        public void OnSelect(BaseEventData data) => tree?.ShowDetails(this);
        public void OnDeselect(BaseEventData data) => tree?.HideDetails(this);

#if UNITY_EDITOR
        public void Configure(UpgradeType type, int level, int number, int sectorIndex, Color color,
            UnityEngine.UI.Button nodeButton, GameObject overlay, Vector2[] route)
        {
            upgrade = type;
            targetLevel = level;
            stageNumber = number;
            sector = sectorIndex;
            sectorColor = color;
            button = nodeButton;
            lockedOverlay = overlay;
            connectionPath = route;
        }
#endif
    }
}
