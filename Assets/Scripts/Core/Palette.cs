using UnityEngine;

namespace IndusBuilder.Core
{
    public static class Palette
    {
        public static readonly Color SunKey = Hex("#FFF0D4");
        public static readonly Color SkyBlue = Hex("#9CC8E8");
        public static readonly Color JungleFog = Hex("#B8CEB4");
        public static readonly Color AmbientSky = Hex("#8BBAD9");
        public static readonly Color AmbientEquator = Hex("#B7CBB0");
        public static readonly Color AmbientGround = Hex("#4B3A2A");
        public static readonly Color CreekWater = Hex("#2D7D7B");
        public static readonly Color DeepWater = Hex("#1A4E52");
        public static readonly Color RawClay = Hex("#8C3B23");
        public static readonly Color PlasteredClay = Hex("#A85836");
        public static readonly Color FiredTerracotta = Hex("#B05432");
        public static readonly Color BambooGreen = Hex("#477029");
        public static readonly Color TorchFlame = Hex("#FF9A3C");
        public static readonly Color HudDark = Hex("#18201B");
        public static readonly Color HudLight = Hex("#F2EDE2");
        public static readonly Color HudAccent = Hex("#E59A38");
        private static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.white;
        }
    }
}
