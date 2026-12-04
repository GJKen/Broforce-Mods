namespace JotabroMod
{
    internal sealed class MookPickupState
    {
        internal const float Duration = 0.15f;
        private readonly float[] frameEnds;
        private static readonly float[] horizontalBlend = { 0f, 0f, 0f, 0.2f, 0.75f, 1f, 1f };
        private static readonly float[] lift = { 0f, 0f, 0f, 0f, 10f, 18f, 20f };
        private float elapsed;
        internal int Frame { get; private set; }
        internal bool Carrying { get { return Frame == frameEnds.Length; } }

        internal MookPickupState(float[] frameDurations)
        {
            // The source retains its review timing. Fit only the transition
            // poses into the gameplay duration; the last pose holds forever.
            frameEnds = new float[frameDurations.Length - 1];
            float total = 0f, cumulative = 0f;
            for (int i = 0; i < frameEnds.Length; i++) total += frameDurations[i];
            for (int i = 0; i < frameEnds.Length; i++)
            {
                cumulative += frameDurations[i];
                frameEnds[i] = Duration * cumulative / total;
            }
            frameEnds[frameEnds.Length - 1] = Duration;
        }

        internal void Begin() { Frame = 0; elapsed = 0f; }

        internal void Advance(float seconds)
        {
            elapsed += seconds;
            while (!Carrying && elapsed >= frameEnds[Frame]) Frame++;
        }

        internal int BodyCell(bool groundDash, bool crouching, bool running, int movementFrame)
        {
            // Pickup always completes before movement can choose a carry pose.
            if (!Carrying) return 480 + Frame;
            int phase = System.Math.Max(0, movementFrame) % 8;
            if (crouching) return 496 + phase;
            if (groundDash) return 488 + phase;
            return running ? 504 + phase : 486;
        }

        internal int LadderBodyCell(bool moving, int movementFrame)
        {
            if (!Carrying) return 480 + Frame;
            return moving ? 472 + System.Math.Max(0, movementFrame) % 8 : 486;
        }

        internal static int ArmCell(int body)
        {
            if (body >= 472 && body <= 479)
                return body < 476 ? 76 + body - 472 : 92 + body - 476;
            // Crouch uses the free first-row cells after the standing collar mask.
            if (body >= 504) return 56 + body - 504;
            return body >= 496 ? 22 + body - 496 : 96 + body - 480;
        }

        // Feet stay planted until the embrace, then rise to the head.
        // Keep the enemy's frozen pose: these are translations, not reactions.
        internal float EnemyX(float startX)
        {
            return startX * (1f - horizontalBlend[Frame]);
        }

        internal float EnemyY(float startY)
        {
            return Frame < 4 ? startY : lift[Frame];
        }
    }
}
