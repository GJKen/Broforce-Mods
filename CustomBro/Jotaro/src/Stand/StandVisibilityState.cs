namespace JotaroMod
{
    internal enum StandPhase { Hidden, Appearing, Visible, Disappearing }

    internal sealed class StandVisibilityState
    {
        internal const float IdleDelay = 5f;
        internal const float FadeInDuration = 0.1f;
        internal const float FadeOutDuration = 0.8f;
        internal const int FadeInCell = 32;
        internal const int FadeOutCell = 48;
        private float idleTime;
        internal StandPhase Phase { get; private set; }
        internal float TransitionTime { get; private set; }
        private float TransitionDuration { get { return Phase == StandPhase.Appearing ? FadeInDuration : FadeOutDuration; } }
        internal bool Ready { get { return Phase == StandPhase.Visible; } }
        internal bool Visible { get { return Phase != StandPhase.Hidden; } }
        internal int AnimationCell
        {
            get
            {
                if (Phase != StandPhase.Appearing && Phase != StandPhase.Disappearing) return -1;
                int frame = System.Math.Min(15, (int)((TransitionTime + 0.000001f) / TransitionDuration * 16));
                return (Phase == StandPhase.Appearing ? FadeInCell : FadeOutCell) + frame;
            }
        }

        internal void Advance(float seconds, bool summon, bool activity)
        {
            idleTime = activity ? 0f : idleTime + seconds;
            if (summon && (Phase == StandPhase.Hidden || Phase == StandPhase.Disappearing))
            {
                TransitionTime = Phase == StandPhase.Hidden ? 0f :
                    FadeInDuration * (1f - TransitionTime / FadeOutDuration);
                Phase = StandPhase.Appearing;
                return;
            }
            AdvanceTransition(seconds);
            if (Phase == StandPhase.Visible && idleTime >= IdleDelay)
            {
                Phase = StandPhase.Disappearing;
                TransitionTime = 0f;
            }
        }

        internal void AdvanceTransition(float seconds)
        {
            if (Phase != StandPhase.Appearing && Phase != StandPhase.Disappearing) return;
            TransitionTime = System.Math.Min(TransitionDuration, TransitionTime + seconds);
            if (TransitionTime + 0.000001f < TransitionDuration) return;
            Phase = Phase == StandPhase.Appearing ? StandPhase.Visible : StandPhase.Hidden;
            TransitionTime = 0f;
        }

        internal void Receive(StandPhase phase, float elapsed)
        {
            Phase = phase;
            TransitionTime = System.Math.Max(0f, System.Math.Min(TransitionDuration, elapsed));
        }

        internal void Dismiss()
        {
            if (Phase == StandPhase.Hidden || Phase == StandPhase.Disappearing) return;
            TransitionTime = Phase == StandPhase.Appearing ?
                FadeOutDuration * (1f - TransitionTime / FadeInDuration) : 0f;
            Phase = StandPhase.Disappearing;
        }

        internal void Hide()
        {
            Phase = StandPhase.Hidden;
            TransitionTime = idleTime = 0f;
        }
    }
}
