using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

namespace EnemyAIEnhancement
{
    [HarmonyPatch(typeof(PolymorphicAI), "LateUpdate")]
    internal static class ShareNinjaState
    {
        private static void Postfix(PolymorphicAI __instance, Mook ___mook)
        { Controller.ShareNinjaReveal(__instance, ___mook); }
    }

    [HarmonyPatch(typeof(MookNinjaAI), "FullyAlert")]
    internal static class PreserveNinjaAmbush
    {
        private static void Prefix(MookNinjaAI __instance, out bool __state)
        { __state = !__instance.IsRevealed(); }

        private static void Postfix(MookNinjaAI __instance, Mook ___mook, bool __state)
        { Controller.TrackNinjaWarning(__instance, ___mook, __state); }
    }

    [HarmonyPatch(typeof(ScoutAI), "FullyAlert")]
    internal static class ChooseScoutEscape
    {
        private static void Prefix(ScoutAI __instance, Mook ___mook, out bool __state)
        { __state = Controller.PrepareScoutAlert(__instance, ___mook); }

        private static void Postfix(ScoutAI __instance, Mook ___mook, bool __state)
        { if (__state) Controller.TrackScout(__instance, ___mook); }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var nearest = AccessTools.Method(typeof(Map), "GetNearestMookInterestPoint", null, null);
            var select = AccessTools.Method(typeof(Controller), "SelectScoutPoint", null, null);
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, nearest))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0, null);
                    instruction.operand = select;
                }
                yield return instruction;
            }
        }
    }

    [HarmonyPatch(typeof(PolymorphicAI), "Update")]
    internal static class ObserveEnemy
    {
        private static void Postfix(PolymorphicAI __instance, Mook ___mook, ref int ___seenEnemyNum)
        {
            if (Controller.DiscoveryPending(__instance)) return;
            Controller.LocalIntel(__instance, ___mook, ref ___seenEnemyNum);
            Controller.Tick(__instance, ___mook, ref ___seenEnemyNum, false);
        }
    }

    [HarmonyPatch]
    internal static class PlanCombat
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (System.Type type in new[] { typeof(MookTrooperAI), typeof(MookBazookaAi), typeof(PolymorphicAI),
                typeof(SuicideAI), typeof(BigGuyAI), typeof(SkinlessMookAI), typeof(AlienBruteAI), typeof(AlienMelterAI) })
                yield return AccessTools.Method(type, "DoAlertedThink", null, null);
        }
        private static bool Prefix(PolymorphicAI __instance, Mook ___mook, ref int ___seenEnemyNum)
        {
            return !Controller.Tick(__instance, ___mook, ref ___seenEnemyNum, true);
        }
    }

    [HarmonyPatch(typeof(PolymorphicAI), "GetPlayerRange")]
    internal static class KeepThrowAim
    {
        private static bool Prefix(PolymorphicAI __instance, Mook ___mook,
            ref float xRange, ref float yRange, ref bool __result)
        {
            if (!Controller.ThrowRange(__instance, ___mook, ref xRange, ref yRange)) return true;
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(MookRiotShield), "DisarmShield")]
    internal static class ReleaseUnarmedShield
    {
        private static void Prefix(MookRiotShield __instance) { Controller.ReleaseShield(__instance); }
    }

    [HarmonyPatch(typeof(PolymorphicAI), "FullyAlert")]
    internal static class RememberAlert
    {
        private static void Prefix(PolymorphicAI __instance, out bool __state)
        { __state = __instance.mentalState != MentalState.Alerted; }

        private static void Postfix(PolymorphicAI __instance, Mook ___mook, float x, float y, int playerNum, bool __state)
        {
            Controller.RememberAlert(__instance, ___mook, x, y, playerNum);
            if (__state)
            {
                Controller.ReactToPlayer(__instance, ___mook, playerNum);
                VehicleController.ReactToPlayer(__instance, playerNum);
            }
        }
    }

    [HarmonyPatch]
    internal static class DetonateInRange
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new MethodBase[] { AccessTools.Method(typeof(SuicideAI), "GetInput", null, null),
                AccessTools.Method(typeof(UndeadSuicideAI), "GetInput", null, null),
                AccessTools.Method(typeof(AlienMelterAI), "GetInput", null, null) };
        }

        private static void Postfix(PolymorphicAI __instance, Mook ___mook, ref bool fire, ref bool special1)
        {
            if (!Controller.DetonateNearPlayer(__instance, ___mook)) return;
            fire = true;
            special1 = false;
        }
    }

    [HarmonyPatch(typeof(PolymorphicAI), "Sync")]
    internal static class ObserveReplica
    {
        private static void Postfix(PolymorphicAI __instance)
        {
            Mook mook = __instance.GetComponent<Mook>();
            Controller.SyncScout(__instance, mook);
            Controller.SyncGroundPath(__instance, mook);
            if (Plugin.Enabled && !__instance.IsMine && mook != null && Controller.Kind(__instance, mook) != EnemyKind.Unsupported)
                Controller.ReceivedQueues++;
        }
    }

    // Mook.OnDestroy does not call NetworkObject.OnDestroy.
    [HarmonyPatch(typeof(Mook), "OnDestroy")]
    internal static class ForgetMookVariantName
    {
        private static void Prefix(Mook __instance) { EnemyCatalogue.Forget(__instance); }
    }

    [HarmonyPatch(typeof(NetworkObject), "OnDestroy")]
    internal static class ForgetDestroyedEnemy
    {
        private static void Prefix(NetworkObject __instance)
        {
            EnemyCatalogue.Forget(__instance);
            WormController.Forget(__instance);
            VehicleController.Forget(__instance);
            BossController.Forget(__instance);
            PolymorphicAI ai = __instance as PolymorphicAI;
            if (ai != null) Controller.Forget(ai);
        }
    }
}
