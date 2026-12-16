namespace MichaelBroMod
{
    internal sealed class SlaughterState
    {
        internal const float Duration = 6f;
        internal const float KillBonus = 1f;
        internal float Remaining { get; private set; }
        internal float Elapsed { get; private set; }
        internal bool Active { get { return Remaining > 0f; } }
        internal int DamageMultiplier { get { return 1; } }
        internal float MovementMultiplier { get { return Active ? 1.35f : 1f; } }
        internal float AttackMultiplier { get { return Active ? 1.5f : 1f; } }

        internal bool Begin()
        {
            if (Active) return false;
            Remaining = Duration;
            Elapsed = 0f;
            return true;
        }

        internal void Advance(float seconds)
        {
            if (seconds <= 0f || !Active) return;
            Elapsed += seconds;
            Remaining = System.Math.Max(0f, Remaining - seconds);
        }

        internal bool RewardKill()
        {
            if (!Active) return false;
            Remaining += KillBonus;
            return true;
        }

        internal void Cancel() { Remaining = 0f; Elapsed = 0f; }
    }
}
