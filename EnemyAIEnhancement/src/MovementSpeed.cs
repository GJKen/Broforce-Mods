using HarmonyLib;

namespace EnemyAIEnhancement
{
    internal static class MovementSpeedController
    {
        internal static float Multiplier(Unit unit)
        {
            if (!Plugin.Enabled || Plugin.Settings == null || unit == null || (unit.Syncronize && !unit.IsMine)) return 1f;
            EnemyId enemy = EnemyCatalogue.Identify(unit);
            if (!EnemyTuning.Supports(enemy, Enhancement.MovementSpeed) || !Plugin.Settings.Has(enemy, Enhancement.MovementSpeed)) return 1f;
            return Plugin.Settings.Value(enemy, Enhancement.MovementSpeed);
        }
    }

    [HarmonyPatch(typeof(TestVanDammeAnim), "CalculateMovement")]
    internal static class ScaleCharacterMovementInput
    {
        private static void Prefix(TestVanDammeAnim __instance, out float __state)
        {
            __state = __instance.speed;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) __instance.speed *= multiplier;
        }

        private static void Postfix(TestVanDammeAnim __instance, float __state)
        { __instance.speed = __state; }
    }

    [HarmonyPatch(typeof(TestVanDammeAnim), "RunMovement")]
    internal static class ScaleCharacterMovement
    {
        private static void Prefix(TestVanDammeAnim __instance, out float __state)
        {
            __state = __instance.speed;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) __instance.speed *= multiplier;
        }

        private static void Postfix(TestVanDammeAnim __instance, float __state)
        { __instance.speed = __state; }
    }

    [HarmonyPatch(typeof(AlienClimber), "RunMovement")]
    internal static class ScaleClimberMovement
    {
        private static void Prefix(AlienClimber __instance, DirectionEnum ___wallAttachDirection, out float __state)
        {
            __state = __instance.speed;
            if (___wallAttachDirection == DirectionEnum.None) return;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) __instance.speed *= multiplier;
        }

        private static void Postfix(AlienClimber __instance, float __state)
        { __instance.speed = __state; }
    }

    [HarmonyPatch(typeof(Tank), "Update")]
    internal static class ScaleVehicleMovementSpeed
    {
        private static void Prefix(Tank __instance, out float __state)
        {
            __state = __instance.tankSpeed;
            if (__instance is Mookopter || __instance is MookBlimp) return;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) __instance.tankSpeed *= multiplier;
        }

        private static void Postfix(Tank __instance, float __state)
        { __instance.tankSpeed = __state; }
    }

    [HarmonyPatch(typeof(Mookopter), "RunMovement")]
    internal static class ScaleKopterMovement
    {
        private static void Prefix(Mookopter __instance, ref float ___t, out float __state)
        {
            __state = ___t;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) ___t *= multiplier;
        }

        private static void Postfix(ref float ___t, float __state)
        { ___t = __state; }
    }

    [HarmonyPatch(typeof(MookBlimp), "RunMovement")]
    internal static class ScaleBlimpMovement
    {
        private static void Prefix(MookBlimp __instance, ref float ___t, out float __state)
        {
            __state = ___t;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) ___t *= multiplier;
        }

        private static void Postfix(ref float ___t, float __state)
        { ___t = __state; }
    }
}
