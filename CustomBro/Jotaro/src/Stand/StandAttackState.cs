using System;

namespace JotaroMod
{
    internal sealed class StandAttackState
    {
        internal const float HoldDelay = 0.25f;
        internal const float Range = 32f * 1.8f;
        internal const double FrameDuration = 0.02;
        internal const int FrameCount = 11;
        internal const int HitDamage = 2;
        internal const float FistReach = 12f;
        internal const float FistHeight = 4f;
        internal const float HitRadius = 8f;
        // A target below the owner needs the stand behind its fist. Allow
        // Range + |(12, 4)| for the pose; damage still uses the owner's Range.
        internal const float PoseLimit = Range + 13f;
        private float heldTime;
        private double frameTime;
        internal bool HoldReady { get { return heldTime >= HoldDelay; } }
        internal bool Attacking { get; private set; }
        internal int AnimationFrame { get; private set; }

        internal bool Advance(float seconds, bool held, bool allowed)
        {
            return Animate(seconds, UpdateHold(seconds, held, allowed));
        }

        internal bool UpdateHold(float seconds, bool held, bool allowed)
        {
            if (!held || !allowed)
            {
                heldTime = 0f;
                return false;
            }
            heldTime += seconds;
            return HoldReady;
        }

        internal bool Animate(float seconds, bool attacking)
        {
            if (!attacking || !Attacking)
            {
                frameTime = 0;
                AnimationFrame = 0;
                Attacking = attacking;
                return attacking;
            }
            frameTime += seconds;
            int steps = (int)((frameTime + 0.00000001) / FrameDuration);
            if (steps == 0) return false;
            // Source frames 3, 6, 9 and 12 start distinct punches; the
            // intervening extension/trail/retraction poses do not hit again.
            for (int step = 1; step <= System.Math.Min(steps, FrameCount); step++)
            {
                int frame = (AnimationFrame + step) % FrameCount;
                if (frame != 0 && frame != 3 && frame != 6 && frame != 9) continue;
                AnimationFrame = frame;
                // If a slow frame crosses a punch, display that punch now.
                // Drop skipped time instead of queuing invisible burst damage.
                frameTime = steps > step ? 0 : System.Math.Max(0, frameTime - step * FrameDuration);
                return true;
            }
            AnimationFrame = (AnimationFrame + steps) % FrameCount;
            frameTime = System.Math.Max(0, frameTime - steps * FrameDuration);
            return false;
        }

        internal static bool InRange(float dx, float dy)
        {
            return dx * dx + dy * dy <= Range * Range;
        }

        internal static bool PreferTarget(int health, float distance, int currentHealth, float currentDistance)
        {
            bool living = health > 0;
            bool currentLiving = currentHealth > 0;
            if (living != currentLiving) return living;
            return distance < currentDistance;
        }
    }
}
