namespace JotabroMod
{
    internal sealed class MookPickupInput
    {
        internal bool KnifeHeld { get; private set; }
        internal bool KnifePressed { get; private set; }
        internal bool Ready { get; private set; }

        internal void Update(bool knife, bool flex)
        {
            KnifePressed = knife && !KnifeHeld;
            Ready = knife && flex;
            KnifeHeld = knife;
        }
    }
}
