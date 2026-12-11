using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;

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

    [HarmonyPatch]
    internal static class ScaleCharacterMovement
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(TestVanDammeAnim), "CalculateMovement", null, null);
            yield return AccessTools.Method(typeof(TestVanDammeAnim), "RunMovement", null, null);
        }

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

    [HarmonyPatch]
    internal static class ScaleAircraftMovement
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Mookopter), "RunMovement", null, null);
            yield return AccessTools.Method(typeof(MookBlimp), "RunMovement", null, null);
        }

        private static void Prefix(Tank __instance, ref float ___t, out float __state)
        {
            __state = ___t;
            float multiplier = MovementSpeedController.Multiplier(__instance);
            if (multiplier != 1f) ___t *= multiplier;
        }

        private static void Postfix(ref float ___t, float __state)
        { ___t = __state; }
    }
}
