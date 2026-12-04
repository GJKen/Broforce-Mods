using System;

namespace JotabroMod
{
    internal sealed class StandVoiceEnvelope
    {
        internal const float FadeOutSeconds = 0.22f;
        internal float Volume { get; private set; }

        internal float Advance(float seconds, bool attacking)
        {
            Volume = attacking ? System.Math.Min(1f, Volume + seconds / 0.04f) :
                System.Math.Max(0f, Volume - seconds / FadeOutSeconds);
            return Volume;
        }
    }
}
