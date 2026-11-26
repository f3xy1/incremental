#if UNITY_EDITOR
using TMPro;
using UnityEngine;

namespace VhsInheritance
{
    public sealed partial class VhsUpgradeTree
    {
        public static VhsUpgradeTree Author(Transform card, VhsGameController owner, VhsGameConfig config)
        {
            var root = VhsUIFactory.Rect("UpgradeTree", card, new Vector2(0, 1), new Vector2(0, 1),
                Vector2.one * 0.5f, new Vector2(790, -484), new Vector2(1484, 660));
            var tree = root.gameObject.AddComponent<VhsUpgradeTree>();
            tree.game = owner;
            Color[] colors = { new Color32(191, 89, 124, 255), new Color32(54, 141, 131, 255),
                new Color32(173, 122, 38, 255), new Color32(112, 91, 165, 255) };
            string[] names = { "ПЕРСОНАЖ", "САЛОН", "ЭКОНОМИКА", "ПРОЧЕЕ" };
            UpgradeType[][] branches = {
                new[] { UpgradeType.CarryCapacity, UpgradeType.WalkSpeed },
                new[] { UpgradeType.BasketCapacity, UpgradeType.ShelfCapacity, UpgradeType.ExtraGenre },
                new[] { UpgradeType.Signage, UpgradeType.OrderPayout, UpgradeType.VisitorPatience },
                new[] { UpgradeType.AudioCassettes, UpgradeType.CounterAssistant }
            };
            for (int s = 0; s < branches.Length; s++)
            {
                bool left = s == 0 || s == 3;
                bool top = s < 2;
                float direction = left ? -1 : 1;
                float vertical = top ? 1 : -1;
                Vector2 junction = new Vector2(direction * 154, vertical * 172);
                tree.AddLine("RootTo" + names[s], Vector2.zero, junction, s, -1, 0, colors[s]);
                var label = Text("Sector" + s, root, names[s], 24, colors[s],
                    new Vector2(direction * 380, vertical * 316), new Vector2(540, 32), TextAlignmentOptions.Center);
                label.gameObject.SetActive(false);
                tree.sectorLabels.Add(label);
                for (int b = 0; b < branches[s].Length; b++)
                {
                    var type = branches[s][b];
                    var track = config.GetTrack(type);
                    float y = vertical * (branches[s].Length == 2 ? 235 - b * 102 : 267 - b * 94);
                    Vector2 entry = new Vector2(junction.x, y);
                    tree.AddLine(type + "Trunk", junction, entry, s, b, 0, colors[s]);
                    bool includeBase = s == 0 && track.values.Count == 3;
                    int firstLevel = includeBase ? 0 : 1;
                    Vector2 previous = entry;
                    for (int level = firstLevel; level < track.values.Count; level++)
                    {
                        int number = level - firstLevel + 1;
                        Vector2 position = new Vector2(direction * (242 + (number - 1) * 139), y);
                        tree.AddStage(type, level, number, s, b, colors[s], previous, position);
                        previous = position;
                    }
                }
            }
            // Connection lines render underneath every circular node.
            foreach (var node in tree.nodes) node.transform.SetAsLastSibling();
            Image("CentralPlaceholderRim", root, Vector2.zero, Vector2.one * 114, VhsVectorArt.Circle(), new Color32(97, 84, 115, 255));
            Image("CentralPlaceholder", root, Vector2.zero, Vector2.one * 106, VhsVectorArt.Circle(), new Color32(226, 217, 231, 255));
            var tip = VhsUIFactory.Panel("UpgradeDetails", root, new Color32(251, 247, 239, 255),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(400, 232));
            tip.raycastTarget = false;
            tree.tooltip = (RectTransform)tip.transform;
            tree.tooltipTitle = TipText(tip.transform, "Title", 25, 20, 16, 260, 36, true);
            tree.tooltipPrice = TipText(tip.transform, "Cost", 25, 282, 16, 98, 36, true);
            tree.tooltipPrice.alignment = TextAlignmentOptions.MidlineRight;
            tree.tooltipDescription = TipText(tip.transform, "Description", 20, 20, 62, 360, 62);
            tree.tooltipEffect = TipText(tip.transform, "Transition", 23, 20, 130, 360, 52, true);
            tree.tooltipStatus = TipText(tip.transform, "Status", 18, 20, 185, 360, 28);
            tip.gameObject.SetActive(false);
            tree.AuthorConnectionsInPlace();
            return tree;
        }

        public void AuthorAssistantStagesInPlace(VhsGameConfig config)
        {
            var track = config.GetTrack(UpgradeType.CounterAssistant);
            var previous = nodes.Find(node => node.Upgrade == UpgradeType.CounterAssistant && node.TargetLevel == 1);
            if (previous == null) return;
            UnityEditor.Undo.RecordObject(this, "Extend assistant upgrades");
            for (int level = 2; level < track.values.Count; level++)
            {
                var existing = nodes.Find(node => node.Upgrade == UpgradeType.CounterAssistant && node.TargetLevel == level);
                if (existing != null)
                {
                    previous = existing;
                    continue;
                }

                Vector2 start = ((RectTransform)previous.transform).anchoredPosition;
                int lineIndex = connections.Count;
                previous = AddStage(UpgradeType.CounterAssistant, level, level, previous.Sector, previous.Branch,
                    previous.SectorColor, start, start + Vector2.left * 139f);
                var line = connections[lineIndex].image.gameObject;
                UnityEditor.Undo.RegisterCreatedObjectUndo(line, "Connect assistant upgrade");
                UnityEditor.Undo.RegisterCreatedObjectUndo(previous.gameObject, "Create assistant upgrade");
                line.transform.SetSiblingIndex(0);
            }
        }

        private VhsUpgradeNode AddStage(UpgradeType type, int level, int number, int sector, int branch, Color color,
            Vector2 from, Vector2 position)
        {
            AddLine(type + "To" + number, from, position, sector, branch, level, color);
            var nodeRect = VhsUIFactory.Rect(type + "_" + Roman(number), transform, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.one * 0.5f, position, Vector2.one * 78);
            var halo = Image("Halo", nodeRect, Vector2.zero, Vector2.one * 98, VhsVectorArt.Circle(), Color.clear);
            var rim = Image("Rim", nodeRect, Vector2.zero, Vector2.one * 78, VhsVectorArt.Circle(), color);
            rim.raycastTarget = true;
            var fill = Image("Fill", nodeRect, Vector2.zero, Vector2.one * 70, VhsVectorArt.Circle(), new Color32(247, 243, 236, 255));
            var icon = Image("IconAndRoman", nodeRect, Vector2.zero, Vector2.one * 66, VhsVectorArt.UpgradeStageIcon(type, number), color);
            var button = nodeRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = fill;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Automatic };
            var node = nodeRect.gameObject.AddComponent<VhsUpgradeNode>();
            node.Configure(type, level, number, sector, branch, color, button, halo, rim, fill, icon);
            nodes.Add(node);
            return node;
        }

        public void AuthorConnectionsInPlace()
        {
            UnityEditor.Undo.RecordObject(this, "Unify upgrade hover connections");
            if (highlightedPath == null)
            {
                var overlay = VhsUIFactory.Rect("HoverPath", transform, Vector2.one * 0.5f, Vector2.one * 0.5f,
                    Vector2.one * 0.5f, Vector2.zero, ((RectTransform)transform).rect.size);
                highlightedPath = overlay.gameObject.AddComponent<VhsUpgradePath>();
                highlightedPath.raycastTarget = false;
                UnityEditor.Undo.RegisterCreatedObjectUndo(overlay.gameObject, "Create continuous hover path");
            }
            if (highlightedPath.GetComponent<CanvasRenderer>() == null)
                UnityEditor.Undo.AddComponent<CanvasRenderer>(highlightedPath.gameObject);
            int firstNodeIndex = transform.childCount;
            foreach (var node in nodes)
            {
                firstNodeIndex = Mathf.Min(firstNodeIndex, node.transform.GetSiblingIndex());
                var root = connections.Find(line => line.sector == node.Sector && line.branch < 0);
                var trunk = connections.Find(line => line.sector == node.Sector && line.branch == node.Branch && line.image.name.EndsWith("Trunk"));
                node.AuthorConnectionPath(new[] { Vector2.zero, EndOf(root.image), EndOf(trunk.image),
                    ((RectTransform)node.transform).anchoredPosition });
            }
            // Every muted branch stays underneath the entire highlighted route; circles cover its ends.
            if (highlightedPath.transform.GetSiblingIndex() < firstNodeIndex) firstNodeIndex--;
            highlightedPath.transform.SetSiblingIndex(firstNodeIndex);
            highlightedPath.gameObject.SetActive(false);
            foreach (var line in connections)
                line.image.color = Color.Lerp(line.color, new Color32(226, 219, 227, 255), 0.72f);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private Vector2 EndOf(UnityEngine.UI.Image line)
        {
            var rect = line.rectTransform.rect;
            return transform.InverseTransformPoint(line.transform.TransformPoint(new Vector2(rect.xMax, rect.center.y)));
        }

        public void AuthorTooltipLayoutInPlace()
        {
            UnityEditor.Undo.RecordObjects(new UnityEngine.Object[] { tooltip, tooltipTitle.rectTransform,
                tooltipPrice.rectTransform, tooltipDescription.rectTransform, tooltipEffect.rectTransform,
                tooltipStatus.rectTransform }, "Adjust upgrade tooltip layout");
            tooltip.sizeDelta = new Vector2(400, 232);
            tooltipTitle.rectTransform.sizeDelta = new Vector2(260, 36);
            tooltipPrice.rectTransform.anchoredPosition = new Vector2(282, -16);
            tooltipDescription.rectTransform.sizeDelta = new Vector2(360, 62);
            tooltipEffect.rectTransform.sizeDelta = new Vector2(360, 52);
            tooltipStatus.rectTransform.sizeDelta = new Vector2(360, 28);
        }

        private void AddLine(string name, Vector2 from, Vector2 to, int sector, int branch, int targetLevel, Color color)
        {
            Vector2 delta = to - from;
            var image = Image(name, transform, (from + to) * 0.5f, new Vector2(delta.magnitude, 4.5f),
                VhsSpriteFactory.White(), Color.Lerp(color, new Color32(226, 219, 227, 255), 0.72f));
            image.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            connections.Add(new Connection { image = image, sector = sector, branch = branch, targetLevel = targetLevel, color = color });
        }

        private static UnityEngine.UI.Image Image(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
        {
            var rect = VhsUIFactory.Rect(name, parent, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, position, size);
            var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
            Vector2 position, Vector2 bounds, TextAlignmentOptions alignment)
        {
            return VhsUIFactory.Text(name, parent, text, size, color, alignment,
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, position, bounds, true);
        }

        private static TextMeshProUGUI TipText(Transform parent, string name, float fontSize, float x, float y, float width, float height, bool bold = false)
        {
            return VhsUIFactory.Text(name, parent, "", fontSize, new Color32(60, 49, 70, 255), TextAlignmentOptions.MidlineLeft,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), bold);
        }
    }
}
#endif
