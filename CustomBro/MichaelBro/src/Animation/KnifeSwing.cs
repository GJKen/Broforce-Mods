using System;

namespace MichaelBroMod
{
    // One clock drives the visible knife and the bounded damage window.
    internal sealed class KnifeSwing
    {
        internal const float Duration = 0.36f;
        internal const float HitStart = 0.12f;
        internal const float HitEnd = 0.23f;
        internal float Elapsed { get; private set; }
        internal bool Active { get; private set; }
        internal int Frame
        {
            get
            {
                // The saved downstroke/trail frames occupy exactly the hit window.
                if (Elapsed < HitStart) return System.Math.Min(2, (int)(Elapsed / 0.045f));
                if (Elapsed < HitEnd) return Elapsed < 0.17f ? 3 : 4;
                return System.Math.Min(7, 5 + (int)((Elapsed - HitEnd) / 0.045f));
            }
        }

        internal bool Begin()
        {
            if (Active) return false;
            Active = true;
            Elapsed = 0f;
            return true;
        }

        // Intersect intervals so a dropped frame cannot skip the whole strike.
        internal bool Advance(float seconds)
        {
            if (!Active || seconds <= 0f) return false;
            float previous = Elapsed;
            Elapsed += seconds;
            bool contact = previous < HitEnd && Elapsed >= HitStart;
            if (Elapsed >= Duration) Active = false;
            return contact;
        }

        internal void Cancel() { Active = false; Elapsed = 0f; }
    }
}
