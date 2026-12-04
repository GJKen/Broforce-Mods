namespace JotabroMod
{
    internal sealed class StandBarrageTiming
    {
        // Ignore the quiet recording tail (-50 dBFS), without treating the
        // gaps between individual syllables as separate attacks.
        private const float AudibleLevel = 0.003162278f;
        internal const float EndLeadSeconds = 0.2f;
        internal int FirstSample { get; private set; }
        internal int EndSample { get; private set; }

        internal StandBarrageTiming(float[] samples, int channels, int frequency)
        {
            FirstSample = samples.Length / channels;
            for (int i = 0; i < samples.Length; i++)
            {
                if (System.Math.Abs(samples[i]) <= AudibleLevel) continue;
                FirstSample = System.Math.Min(FirstSample, i / channels);
                EndSample = i / channels + 1;
            }
            // Stop at the voice's low-volume release, before its near-silent tail.
            EndSample = System.Math.Max(FirstSample, EndSample - (int)(frequency * EndLeadSeconds));
        }

        internal bool CanAttack(int sample, bool playing)
        {
            return playing && sample >= FirstSample && sample < EndSample;
        }
    }
}
