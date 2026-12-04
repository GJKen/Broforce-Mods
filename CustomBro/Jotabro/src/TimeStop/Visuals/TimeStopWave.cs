namespace JotabroMod
{
    internal static class TimeStopWave
    {
        internal const float EffectDuration = 1f;
        internal const float ChargeEnd = 0.18f;
        internal const float RimHalfWidth = 0.006f;
        internal const float SecondaryRadiusScale = 0.78f;
        private const float ExpansionEnd = 1f;

        internal static float Expansion(float phase)
        {
            return Clamp01((phase - ChargeEnd) / (ExpansionEnd - ChargeEnd));
        }

        internal static float Radius(float progress, float farCorner)
        {
            // The smaller trailing ring must clear the farthest corner too.
            return 0.025f + (farCorner + 0.125f) / SecondaryRadiusScale * (float)System.Math.Pow(progress, 1.6);
        }

        internal static float RecoveryRadius(float phase, float farCorner)
        {
            float progress = 1f - Clamp01(phase);
            // Collapse the seed disk too, so no black-and-white spot remains
            // when the white rim reaches the caster at the end of recovery.
            return 0.025f * progress + (farCorner + 0.125f) / SecondaryRadiusScale * (float)System.Math.Pow(progress, 1.6);
        }

        internal static float FrozenBlend(float phase, float farCorner)
        {
            // Invert the radius curve to find when the last visible corner is
            // reached, including off-center casts and different aspect ratios.
            float coverage = (float)System.Math.Pow((farCorner + RimHalfWidth - 0.025f) /
                ((farCorner + 0.125f) / SecondaryRadiusScale), 1.0 / 1.6);
            float start = ChargeEnd + (ExpansionEnd - ChargeEnd) * coverage;
            float blend = Clamp01((phase - start) / (1f - start));
            return blend * blend * (3f - 2f * blend);
        }

        private static float Clamp01(float value) { return System.Math.Max(0f, System.Math.Min(1f, value)); }
    }
}
