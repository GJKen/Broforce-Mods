namespace JotabroMod
{
    internal static class MookPickupTargets
    {
        internal static bool CanPickUp(Mook mook)
        {
            return CanPickUp(mook, false);
        }

        internal static bool CanPickUp(Mook mook, bool attachedToCarrier)
        {
            return mook != null && mook.health > 0 &&
                (mook.playerNum < 0 || (attachedToCarrier && mook.playerNum == 5)) &&
                !mook.destroyed && mook.gameObject.activeInHierarchy && mook.CanBeThrown();
        }

        internal static Mook Find(float heroX, float heroY, int direction)
        {
            // Match the native throw search area, but filter before choosing
            // the nearest unit so a corpse or heavy enemy cannot mask a soldier.
            float originX = heroX - direction * 12f;
            float nearestDistance = 31f;
            Mook nearest = null;
            for (int i = Map.units.Count - 1; i >= 0; i--)
            {
                Unit unit = Map.units[i];
                if (unit == null) continue;
                Mook candidate = unit.GetComponent<Mook>();
                if (!CanPickUp(candidate)) continue;
                float dx = candidate.X - originX, dy = candidate.Y - heroY;
                if (System.Math.Abs(dx) > 30f || System.Math.Abs(dy) > 12f || (dx < 0f ? -1 : 1) != direction) continue;
                float distance = System.Math.Abs(dx) + System.Math.Abs(dy);
                if (distance >= nearestDistance) continue;
                nearest = candidate;
                nearestDistance = distance;
            }
            return nearest;
        }
    }
}
