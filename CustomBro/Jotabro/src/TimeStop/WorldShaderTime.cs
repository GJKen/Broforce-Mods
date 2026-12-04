namespace JotabroMod
{
    internal sealed class WorldShaderTime
    {
        private float previous;
        internal float Value { get; private set; }

        internal WorldShaderTime(float source)
        {
            previous = Value = source;
        }

        internal void Advance(float source, bool frozen)
        {
            // Unity's shader clock restarts when a new scene is loaded.
            if (source < previous) Value = source;
            else if (!frozen) Value += source - previous;
            previous = source;
        }
    }
}
