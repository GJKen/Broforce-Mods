namespace MichaelBroMod
{
    internal sealed class SlaughterState
    {
        internal const float Duration = 5f;
        internal float Remaining { get; private set; }
        internal bool Active { get { return Remaining > 0f; } }

        internal bool Begin()
        {
            if (Active) return false;
            Remaining = Duration;
            return true;
        }

        internal void Advance(float seconds)
        {
            if (seconds > 0f) Remaining = System.Math.Max(0f, Remaining - seconds);
        }

        internal void Cancel() { Remaining = 0f; }
    }
}
