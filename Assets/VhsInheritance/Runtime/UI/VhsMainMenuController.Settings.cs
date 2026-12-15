#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsMainMenuController
    {
        public void AuthorSettingsArtwork(Transform parent = null)
        {
            if (parent == null) parent = settingsPanel.transform.parent;
            if (settingsPanel != null) DestroyImmediate(settingsPanel);
            var overlay = VhsUIFactory.Rect("Settings", parent, Vector2.zero, Vector2.one,
                Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            settingsPanel = overlay.gameObject;
            // Keep the overlay inactive while assigning the serialized slider references.
            settingsPanel.SetActive(false);
            var shade = overlay.gameObject.AddComponent<Image>();
            shade.color = new Color(0, 0, 0, 0.65f);
            var card = VhsUIFactory.Rect("Card", overlay, Vector2.one * 0.5f, Vector2.one * 0.5f,
                Vector2.one * 0.5f, Vector2.zero, new Vector2(896, 608));
            var background = card.gameObject.AddComponent<Image>();
            background.sprite = Resources.Load<Sprite>("Art/MainMenu/settings_screen_background");
            SettingsText(card, "Header", "Настройки", 64, 60, 20, 776, 90, TextAlignmentOptions.Center);
            var music = SettingsSlider(card, "Music", "Музыка", 160, out var musicValue);
            var sounds = SettingsSlider(card, "Sounds", "Звуки", 320, out var soundsValue);
            var closeRect = SettingsRect("Close", card, 608, 480, 224, 128);
            var closeImage = closeRect.gameObject.AddComponent<Image>();
            closeImage.color = Color.white;
            settingsClose = closeRect.gameObject.AddComponent<Button>();
            settingsClose.targetGraphic = closeImage;
            var colors = settingsClose.colors;
            colors.normalColor = new Color32(183, 183, 183, 89);
            colors.highlightedColor = new Color32(106, 250, 148, 89);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(106, 250, 148, 89);
            settingsClose.colors = colors;
            SettingsText(closeRect, "Label", "Закрыть", 40, 0, 0, 224, 128, TextAlignmentOptions.Center);
            overlay.gameObject.AddComponent<VhsSettingsPanel>().Configure(music, sounds, musicValue, soundsValue);
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private static RectTransform SettingsRect(string name, Transform parent, float x, float y, float w, float h)
            => VhsUIFactory.Rect(name, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, -y), new Vector2(w, h));

        private static TextMeshProUGUI SettingsText(Transform parent, string name, string caption, float size,
            float x, float y, float w, float h, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var text = SettingsRect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            text.text = caption;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = alignment;
            text.fontStyle = FontStyles.Bold;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static Slider SettingsSlider(Transform parent, string name, string caption, float y, out TextMeshProUGUI value)
        {
            var row = SettingsRect(name, parent, 64, y, 768, 96);
            row.gameObject.AddComponent<Image>().color = new Color32(183, 183, 183, 51);
            SettingsText(row, "Caption", caption, 36, 48, 0, 560, 52);
            value = SettingsText(row, "Value", "100", 36, 650, 0, 82, 52, TextAlignmentOptions.MidlineRight);
            return VolumeBar(row, new Color32(106, 250, 148, 255));
        }

        internal static Slider VolumeBar(Transform row, Color tint)
        {
            var track = SettingsRect("Slider", row, 28, 54, 712, 32);
            var hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            void Edge(string edgeName, float x, float top, float w, float h)
            {
                var edge = SettingsRect(edgeName, track, x, top, w, h).gameObject.AddComponent<Image>();
                edge.color = tint; edge.raycastTarget = false;
            }
            Edge("Top", 0, 0, 712, 4); Edge("Bottom", 0, 28, 712, 4);
            Edge("Left", 0, 0, 4, 32); Edge("Right", 708, 0, 4, 32);
            var area = VhsUIFactory.Rect("FillArea", track, Vector2.zero, Vector2.one, Vector2.one * 0.5f,
                Vector2.zero, new Vector2(-24, -16));
            var fill = VhsUIFactory.Rect("Fill", area, Vector2.zero, Vector2.one, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
            var fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = tint; fillImage.raycastTarget = false;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.minValue = 0; slider.maxValue = 100; slider.wholeNumbers = true;
            slider.value = 100;
            slider.transition = Selectable.Transition.None;
            slider.targetGraphic = hit;
            return slider;
        }
    }
}
#endif
