namespace JotabroMod
{
    internal sealed class ZiplineAttackState
    {
        internal const int FrameCount = 6;
        internal const float FrameSeconds = 0.033f;
        private double elapsed;
        internal bool Active { get; private set; }
        internal int Frame { get { return System.Math.Min(FrameCount - 1, (int)((elapsed + 0.00000001) / FrameSeconds)); } }
        // Complete source poses live in a private body row, behind no extra arms.
        internal int Cell { get { return 256 + Frame; } }

        internal bool Begin()
        {
            if (Active) return false;
            elapsed = 0;
            Active = true;
            return true;
        }

        internal void Advance(float seconds, bool allowed)
        {
            if (!Active) return;
            elapsed += seconds;
            if (!allowed || elapsed + 0.00000001 >= FrameCount * (double)FrameSeconds) Cancel();
        }

        internal void Cancel() { Active = false; elapsed = 0; }
    }
}
