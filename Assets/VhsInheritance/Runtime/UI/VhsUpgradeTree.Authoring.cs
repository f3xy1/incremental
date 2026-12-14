#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsUpgradeTree
    {
        private static readonly Vector2 Center = Vector2.one * 0.5f;
        private static readonly Vector2 DesignSize = new Vector2(1920, 1080);

        public static VhsUpgradeTree Author(Transform parent, VhsGameController owner, VhsGameConfig config,
            out TextMeshProUGUI money, out Button close)
        {
            var root = VhsUIFactory.Rect("UpgradeTree", parent, Center, Center, Center, Vector2.zero, DesignSize);
            var tree = root.gameObject.AddComponent<VhsUpgradeTree>();
            tree.game = owner;
            Picture("Notebook", root, new Vector2(32, -2.5f), new Vector2(1792, 961), Art("upgrades_background"));
            Label("Caption", root, "Утренняя подготовка", 32, new Vector2(-475, 435), new Vector2(650, 48), TextAlignmentOptions.Left);
            Label("Header", root, "Улучшение салона", 40, new Vector2(-475, 370), new Vector2(650, 60), TextAlignmentOptions.Left);
            money = Label("Money", root, "0$", 40, new Vector2(690, 446), new Vector2(400, 60), TextAlignmentOptions.Right);
            money.color = new Color32(69, 77, 164, 255);
            var arrow = Picture("Close", root, new Vector2(-735.5f, -418), new Vector2(383, 64), Art("upgrades_back_button"));
            close = MakeButton(arrow);
            var hover = Art("upgrades_back_button_hover");
            close.transition = Selectable.Transition.SpriteSwap;
            close.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = hover, selectedSprite = hover };
            Label("Label", arrow.transform, "Вернуться в салон", 40, new Vector2(32, 0), new Vector2(318, 64)).color = money.color;

            Color[] colors = { new Color32(185, 35, 184, 255), new Color32(131, 161, 67, 255),
                new Color32(211, 103, 10, 255), new Color32(126, 25, 232, 255) };
            string[] names = { "Персонаж", "Салон", "Экономика", "Прочее" };
            for (int sector = 0; sector < names.Length; sector++)
            {
                var label = Label("Sector" + sector, root, names[sector], 30, new Vector2(-720, 303), new Vector2(160, 40));
                label.color = colors[sector];
                label.gameObject.SetActive(false);
                tree.sectorLabels.Add(label);
            }

            void Branch(UpgradeType type, string sprite, int sector, int row, int line, int firstLevel = 1)
            {
                var track = config.GetTrack(type);
                var icon = Art("upgrade_" + sprite);
                bool left = sector == 0 || sector == 3;
                float spine = left ? 31 : 33;
                Vector2 origin = new Vector2(spine, sector < 2 ? 62 : -16);
                Vector2 corner = new Vector2(spine, 540 - line);
                Vector2 end = corner;
                for (int level = firstLevel; level < track.values.Count; level++)
                {
                    int number = level - firstLevel + 1;
                    float offset = (number - 1) * 160;
                    float horizontal = left ? -208 - offset : 208 + offset;
                    if (type == UpgradeType.CounterAssistant && number == 4) horizontal = -672;
                    var position = new Vector2(horizontal, 540 - row);
                    end = new Vector2(horizontal, corner.y);
                    var image = Picture(type + "_" + number, root, position, Vector2.one * 96, icon);
                    var button = MakeButton(image);
                    var overlay = Picture("Locked", image.transform, Vector2.zero, Vector2.one * 96, null);
                    overlay.color = new Color(1, 1, 1, 0.35f);
                    Label("Level", overlay.transform, number.ToString(), 32, Vector2.zero, Vector2.one * 96);
                    overlay.gameObject.SetActive(level > 0);
                    var node = image.gameObject.AddComponent<VhsUpgradeNode>();
                    node.Configure(type, level, number, sector, colors[sector], button, overlay.gameObject,
                        new[] { origin, corner, end });
                    tree.nodes.Add(node);
                }
                var path = CreatePath(type + "Path", root);
                path.color = colors[sector];
                path.SetPath(new[] { origin, corner, end }, 2.6f);
            }

            Branch(UpgradeType.CarryCapacity, "handsize", 0, 336, 335, 0);
            Branch(UpgradeType.WalkSpeed, "speed", 0, 464, 461, 0);
            Branch(UpgradeType.BasketCapacity, "bin", 1, 208, 206);
            Branch(UpgradeType.ShelfCapacity, "shelfsize", 1, 336, 335);
            Branch(UpgradeType.ExtraGenre, "drama", 1, 464, 461);
            Branch(UpgradeType.VisitorPatience, "time", 2, 624, 639);
            Branch(UpgradeType.OrderPayout, "income", 2, 752, 752);
            Branch(UpgradeType.Signage, "popularity", 2, 880, 892);
            Branch(UpgradeType.CounterAssistant, "helper", 3, 624, 640);
            Branch(UpgradeType.AudioCassettes, "audio", 3, 752, 753);
            tree.highlightedPath = CreatePath("HoverPath", root);
            tree.highlightedPath.gameObject.SetActive(false);
            foreach (var node in tree.nodes) node.transform.SetAsLastSibling();
            var tip = VhsUIFactory.Panel("UpgradeDetails", root, new Color32(251, 247, 239, 255),
                Center, Center, Center, new Vector2(-540, -259), new Vector2(400, 232));
            tip.raycastTarget = false;
            tree.tooltip = tip.rectTransform;
            tree.tooltipTitle = TipText(tip.transform, "Title", 25, 20, 16, 260, 36, true);
            tree.tooltipPrice = TipText(tip.transform, "Cost", 25, 282, 16, 98, 36, true);
            tree.tooltipPrice.alignment = TextAlignmentOptions.MidlineRight;
            tree.tooltipDescription = TipText(tip.transform, "Description", 20, 20, 62, 360, 62);
            tree.tooltipEffect = TipText(tip.transform, "Transition", 23, 20, 130, 360, 52, true);
            tree.tooltipStatus = TipText(tip.transform, "Status", 18, 20, 185, 360, 28);
            tip.gameObject.SetActive(false);
            return tree;
        }

        private static Sprite Art(string name) => Resources.Load<Sprite>("Art/Upgrades/" + name)
            ?? throw new System.InvalidOperationException("Missing upgrade sprite: " + name);

        private static VhsUpgradePath CreatePath(string name, Transform parent)
        {
            var rect = VhsUIFactory.Rect(name, parent, Center, Center, Center, Vector2.zero, DesignSize);
            var path = rect.gameObject.AddComponent<VhsUpgradePath>();
            path.raycastTarget = false;
            return path;
        }

        private static Button MakeButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            return button;
        }

        private static Image Picture(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite)
        {
            var rect = VhsUIFactory.Rect(name, parent, Center, Center, Center, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, string value, float size,
            Vector2 position, Vector2 bounds, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var rect = VhsUIFactory.Rect(name, parent, Center, Center, Center, position, bounds);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = VhsUITheme.MenuFont;
            label.text = value;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = VhsUITheme.TextColor;
            label.raycastTarget = false;
            return label;
        }

        private static TextMeshProUGUI TipText(Transform parent, string name, float fontSize, float x, float y, float width, float height, bool bold = false)
        {
            return VhsUIFactory.Text(name, parent, "", fontSize, new Color32(60, 49, 70, 255), TextAlignmentOptions.MidlineLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), bold);
        }
    }
}
#endif
