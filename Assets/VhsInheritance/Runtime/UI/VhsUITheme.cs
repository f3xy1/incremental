using TMPro;
using UnityEngine;

namespace VhsInheritance
{
    public static class VhsUITheme
    {
        public const string TextColorHex = "#000671";
        public static readonly Color32 TextColor = new Color32(0, 6, 113, 255);
        public static TMP_FontAsset MenuFont => Resources.Load<TMP_FontAsset>("Fonts/Fet");
    }
}
