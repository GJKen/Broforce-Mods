using UnityEngine;

namespace EnemyAIEnhancement
{
    public enum BossHealthVisibility { Automatic, Always, Hidden }

    public sealed class BossHealthStyle
    {
        public BossHealthVisibility Visibility = BossHealthVisibility.Automatic;
        public bool ShowOnSpawn = true, ShowOnDamage = true, ShowOnHealing = true;
        public float DisplayDuration = 10f;
        public int MaximumVisibleBars;
        public int BarsPerRow = 1;
        public bool StretchLastRow = true;
        public float OffsetX, OffsetY;
        public float Width = 100f, Height = 100f, Border = 2f, FontSize = 14f, TextOutline = 0f;
        public float ShadowAngle = 116.565f, ShadowDistance = 3.354f;
        public Color TextColor = new Color(1f, 0.72f, 0.15f, 1f);
        public Color TextOutlineColor = Color.black, BorderColor = Color.black, ShadowColor = Color.black;
        public Color FillColor = new Color(0.662f, 0f, 0f, 1f), DamageColor = Color.white;

        internal Vector2 ShadowOffset
        {
            get { float angle = ShadowAngle * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ShadowDistance; }
        }

        internal void Normalize()
        {
            BossHealthStyle defaults = new BossHealthStyle();
            if ((int)Visibility < 0 || (int)Visibility > 2) Visibility = defaults.Visibility;
            DisplayDuration = Limit(DisplayDuration, 1f, 60f, defaults.DisplayDuration);
            MaximumVisibleBars = Mathf.Clamp(MaximumVisibleBars, 0, 20);
            BarsPerRow = Mathf.Clamp(BarsPerRow, 1, 4);
            OffsetX = Limit(OffsetX, -2000f, 2000f, 0f);
            OffsetY = Limit(OffsetY, -2000f, 2000f, 0f);
            Width = Limit(Width, 25f, 150f, defaults.Width);
            Height = Limit(Height, 50f, 300f, defaults.Height);
            Border = Limit(Border, 0f, 12f, defaults.Border);
            FontSize = Limit(FontSize, 8f, 36f, defaults.FontSize);
            TextOutline = Limit(TextOutline, 0f, 3f, defaults.TextOutline);
            ShadowAngle = Limit(ShadowAngle, 0f, 360f, defaults.ShadowAngle);
            ShadowDistance = Limit(ShadowDistance, 0f, 12f, defaults.ShadowDistance);
            TextColor = NormalizeColor(TextColor, defaults.TextColor);
            TextOutlineColor = NormalizeColor(TextOutlineColor, defaults.TextOutlineColor);
            BorderColor = NormalizeColor(BorderColor, defaults.BorderColor);
            ShadowColor = NormalizeColor(ShadowColor, defaults.ShadowColor);
            FillColor = NormalizeColor(FillColor, defaults.FillColor);
            DamageColor = NormalizeColor(DamageColor, defaults.DamageColor);
        }

        private static float Limit(float value, float minimum, float maximum, float fallback)
        { return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, minimum, maximum); }

        private static Color NormalizeColor(Color value, Color fallback)
        { return new Color(Limit(value.r, 0f, 1f, fallback.r), Limit(value.g, 0f, 1f, fallback.g),
            Limit(value.b, 0f, 1f, fallback.b), Limit(value.a, 0f, 1f, fallback.a)); }
    }

    public sealed partial class Settings
    {
        public BossHealthStyle BossBar = new BossHealthStyle();
    }
}
