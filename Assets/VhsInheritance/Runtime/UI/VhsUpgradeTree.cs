using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace VhsInheritance
{
    public sealed partial class VhsUpgradeTree : MonoBehaviour
    {
        [Serializable] private sealed class Connection
        {
            public UnityEngine.UI.Image image;
            public int sector;
            public int branch;
            public int targetLevel;
            public Color color;
        }

        [SerializeField] private VhsGameController game;
        [SerializeField] private List<VhsUpgradeNode> nodes = new List<VhsUpgradeNode>();
        [SerializeField] private List<Connection> connections = new List<Connection>();
        [SerializeField] private VhsUpgradePath highlightedPath;
        [SerializeField] private List<TextMeshProUGUI> sectorLabels = new List<TextMeshProUGUI>();
        [SerializeField] private RectTransform tooltip;
        [SerializeField] private TextMeshProUGUI tooltipTitle;
        [SerializeField] private TextMeshProUGUI tooltipDescription;
        [SerializeField] private TextMeshProUGUI tooltipEffect;
        [SerializeField] private TextMeshProUGUI tooltipPrice;
        [SerializeField] private TextMeshProUGUI tooltipStatus;
        private VhsUpgradeNode hovered;
        public IReadOnlyList<VhsUpgradeNode> Nodes => nodes;
        public VhsUpgradeNode Hovered => hovered;

        public void Initialize(VhsGameController owner)
        {
            game = owner;
            foreach (var node in nodes) node.Initialize(this);
            Refresh();
        }

        private void OnEnable() { if (game != null) Initialize(game); }
        private void OnDisable() { if (hovered != null) hovered.Highlight(false); hovered = null; HideTooltip(); }

        public void Refresh()
        {
            if (game == null || game.CurrentSave == null) { HideTooltip(); return; }
            foreach (var node in nodes)
            {
                var track = game.Config.GetTrack(node.Upgrade);
                if (track == null) continue;
                node.Refresh(game.Config.UpgradeLevel(game.CurrentSave.upgradeLevels, node.Upgrade), game.CurrentSave.totalMoney,
                    track, game.CurrentPhase == GamePhase.MorningPrep);
            }
            if (hovered != null) FillTooltip(hovered);
        }

        public void Purchase(VhsUpgradeNode node)
        {
            game.TryPurchaseUpgrade(node.Upgrade, node.TargetLevel);
            Refresh();
        }

        public void ShowDetails(VhsUpgradeNode node)
        {
            if (game == null || game.CurrentSave == null) return;
            if (hovered != null) hovered.Highlight(false);
            hovered = node;
            node.Highlight(true);
            highlightedPath.SetPath(node.ConnectionPath);
            highlightedPath.color = node.SectorColor;
            highlightedPath.gameObject.SetActive(true);
            for (int i = 0; i < sectorLabels.Count; i++) sectorLabels[i].gameObject.SetActive(i == node.Sector);
            FillTooltip(node);
            Vector2 point = ((RectTransform)node.transform).anchoredPosition;
            // Use the central gap on the opposite side of the hub, leaving every node visible.
            var rect = ((RectTransform)transform).rect;
            Vector2 halfSize = tooltip.sizeDelta * 0.5f;
            float y = point.y > 0 ? -185 : 185;
            tooltip.anchoredPosition = new Vector2(Mathf.Clamp(0, rect.xMin + halfSize.x + 8, rect.xMax - halfSize.x - 8),
                Mathf.Clamp(y, rect.yMin + halfSize.y + 8, rect.yMax - halfSize.y - 8));
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
        }

        public void HideDetails(VhsUpgradeNode node)
        {
            if (hovered != node) return;
            node.Highlight(false); hovered = null; HideTooltip();
        }

        private void HideTooltip()
        {
            if (tooltip != null) tooltip.gameObject.SetActive(false);
            if (highlightedPath != null) highlightedPath.gameObject.SetActive(false);
            foreach (var label in sectorLabels) label.gameObject.SetActive(false);
        }

        private void FillTooltip(VhsUpgradeNode node)
        {
            var track = game.Config.GetTrack(node.Upgrade);
            int current = game.Config.UpgradeLevel(game.CurrentSave.upgradeLevels, node.Upgrade);
            int cost = node.TargetLevel > 0 ? track.CostForNextLevel(node.TargetLevel - 1) : 0;
            bool assistant = node.Upgrade == UpgradeType.CounterAssistant;
            tooltipTitle.text = assistant && node.TargetLevel > 1 ? track.EffectAt(node.TargetLevel) : track.title;
            tooltipDescription.text = assistant
                ? "Носит по одной кассете. Ниже — скорость ходьбы и пауза после доставки."
                : Description(node.Upgrade);
            tooltipEffect.text = node.TargetLevel == 0 ? EffectAt(track, 0) : EffectAt(track, node.TargetLevel - 1) + "  →  " + EffectAt(track, node.TargetLevel);
            tooltipPrice.text = cost == 0 ? "БАЗА" : "$" + cost;
            tooltipPrice.color = node.SectorColor;
            tooltipEffect.color = node.SectorColor;
            tooltipStatus.text = current >= node.TargetLevel ? (node.TargetLevel == 0 ? "Базовая ступень уже открыта" : "Уже приобретено") :
                node.TargetLevel > current + 1 ? "Сначала откройте предыдущую ступень" :
                game.CurrentSave.totalMoney < cost ? "Недостаточно денег" :
                game.CurrentPhase != GamePhase.MorningPrep ? "Покупки доступны утром" : "Нажмите на кружок, чтобы купить";
        }

        private string EffectAt(UpgradeTrack track, int level)
        {
            if (track.type != UpgradeType.CounterAssistant || level == 0) return track.EffectAt(level);
            AssistantStats stats = game.Config.GetAssistantStats(level);
            return $"{stats.moveSpeed:0.#} ед/с · {stats.deliveryCooldown:0.#} с";
        }

        public static string Roman(int value)
        {
            string[] digits = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return value > 0 && value < digits.Length ? digits[value] : "X";
        }

        public static string Description(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.CarryCapacity: return "Позволяет носить в руках больше кассет за раз.";
                case UpgradeType.WalkSpeed: return "Персонаж быстрее перемещается по салону.";
                case UpgradeType.BasketCapacity: return "Увеличивает вместимость кучи рядом с аппаратом.";
                case UpgradeType.ShelfCapacity: return "Добавляет свободные места на каждой жанровой полке.";
                case UpgradeType.ExtraGenre: return "Открывает жанр «Драма» и дополнительную полку.";
                case UpgradeType.Signage: return "Привлекает посетителей: новые заказы появляются чаще.";
                case UpgradeType.OrderPayout: return "Увеличивает оплату за каждый выполненный заказ.";
                case UpgradeType.VisitorPatience: return "Посетители дольше ждут кассеты в очереди.";
                case UpgradeType.AudioCassettes: return "Открывает аудиокассеты и отдельную полку для них.";
                case UpgradeType.CounterAssistant: return "Помощник сам берёт кассеты с полок и доставляет часть заказов.";
                default: return string.Empty;
            }
        }
    }
}
