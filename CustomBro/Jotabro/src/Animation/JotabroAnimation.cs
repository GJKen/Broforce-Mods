namespace JotabroMod
{
    // Body and arm cells belong to Neo's 32-column atlases, not Aquabro's.
    internal static class JotabroAnimation
    {
        internal static bool IsCrouching(int body)
        {
            return (body >= 6 && body <= 9) || (body >= 40 && body <= 47);
        }

        internal static bool HasTraversalArms(int body, int gunFrame)
        {
            // Hanging, zipline punches and rope knife poses contain both arms.
            return (body >= 76 && body <= 95) ||
                (body >= 107 && body <= 124) ||
                (body >= 160 && body <= 170) ||
                (body >= 256 && body <= 268);
        }

        internal static int RestingArms(int body)
        {
            // Standing uses private resting arms with the chain above the sleeve.
            if (body == 0) return 21;
            if (body >= 6 && body <= 9) return 0;
            if (body >= 64 && body <= 75) return body;
            if (body >= 32 && body <= 47) return body;
            if (body >= 96 && body <= 103) return body - 64;
            // Push, hanging, melee and special poses retain their native layers.
            return -1;
        }

        internal static int RestingJumpArms(int body, int lift)
        {
            return body + (lift == 2 ? 48 : lift == 1 ? 16 : 0);
        }

        internal static int PunchArms(int body, int gunFrame, int punchingIndex)
        {
            return gunFrame + (punchingIndex % 2) * 5 + (IsCrouching(body) ? 10 : 0);
        }
    }
}
