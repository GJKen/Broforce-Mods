using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Networking;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static readonly Dictionary<NID, bool> DemolitionHeldBombs = new Dictionary<NID, bool>(new WorldIdComparer());
        private static readonly FieldInfo DemolitionCurrentBomb = AccessTools.Field(typeof(DemolitionBro), "currentBomb");
        private static readonly FieldInfo DemolitionGunFrame = AccessTools.Field(typeof(TestVanDammeAnim), "gunFrame");
        private static readonly MethodInfo DemolitionUseFire = AccessTools.Method(typeof(DemolitionBro), "UseFire", null, null);
        private static readonly MethodInfo DemolitionSetGun = AccessTools.Method(typeof(DemolitionBro), "SetGunSprite", null, null);
        private static DemolitionBro _replayingDemolition;

        private static void PatchDemolitionPose()
        {
            PatchWorldMethod(DemolitionUseFire, "DemolitionActionPrefix", "DemolitionActionPostfix", "DemolitionStageTranspiler", null);
            PatchWorldMethod(DemolitionSetGun, null, null, "DemolitionStageTranspiler", null);
            PatchWorldMethod(AccessTools.Method(typeof(TestVanDammeAnim), "Update", null, null), null, "DemolitionBombUpdatePostfix");
        }

        private static bool IsDemolitionPoseSession(DemolitionBro hero)
        {
            return _worldEpoch != 0 && IsWorldSession() && hero.GetType() == typeof(DemolitionBro) && hero.Nid != NID.NoID;
        }

        private static bool DemolitionActionPrefix(DemolitionBro __instance, Projectile ___currentBomb, out byte __state)
        {
            __state = 0;
            if (!IsDemolitionPoseSession(__instance)) return true;
            // Native input can omit a short press or arrive after the bomb is retired.
            // Only the owner's real press selects the throw/detonate animation.
            if (!__instance.IsMine) return ReferenceEquals(_replayingDemolition, __instance);
            if (!__instance.wasFire) __state = (byte)(___currentBomb != null ? 2 : 1);
            return true;
        }

        private static void DemolitionActionPostfix(DemolitionBro __instance, byte __state, bool __runOriginal)
        {
            if (__runOriginal && __instance.IsMine && __state != 0)
                SendDemolitionPose(__instance, __state, PID.TargetOthers);
        }

        private static void DemolitionBombUpdatePostfix(TestVanDammeAnim __instance)
        {
            var hero = __instance as DemolitionBro;
            if (hero == null || !hero.IsMine || !IsDemolitionPoseSession(hero)) return;
            var holding = (Projectile)DemolitionCurrentBomb.GetValue(hero) != null;
            bool previous;
            // Also end the held pose if the bomb is destroyed without a second press.
            if (!DemolitionHeldBombs.TryGetValue(hero.Nid, out previous) || previous != holding)
                SendDemolitionPose(hero, 0, PID.TargetOthers);
        }

        private static void SendDemolitionPose(DemolitionBro hero, byte action, PID target)
        {
            var holding = (Projectile)DemolitionCurrentBomb.GetValue(hero) != null;
            DemolitionHeldBombs[hero.Nid] = holding;
            global::Networking.Networking.RPC<long, NID, byte, bool>(target,
                new RpcSignature<long, NID, byte, bool>(ReceiveDemolitionPoseRPC), _worldEpoch, hero.Nid, action, holding, false);
            _worldHitMessagesPending = true;
        }

        private static void SendDemolitionPoseBaseline(PID target)
        {
            foreach (var player in HeroController.players)
            {
                var hero = player == null ? null : player.character as DemolitionBro;
                if (hero != null && hero.IsMine && IsDemolitionPoseSession(hero)) SendDemolitionPose(hero, 0, target);
            }
        }

        [AllowedRPC]
        private static void ReceiveDemolitionPoseRPC(long epoch, NID id, byte action, bool holding)
        {
            if (!AcceptWorldRpc(epoch) || action > 2 || !IsWorldRpcObject(id, id.OwnerID.AsInt)) return;
            var hero = Registry.GetObject(id) as DemolitionBro;
            if (hero == null || hero.IsMine || hero.health <= 0 || hero.GetType() != typeof(DemolitionBro) ||
                RPCController.CurrentRPC.messageInfo.Sender != (hero.Owner == PID.TargetServer ? PID.ServerID : hero.Owner)) return;
            if (action == 0)
            {
                DemolitionHeldBombs[id] = holding;
                DemolitionSetGun.Invoke(hero, new object[] { (int)DemolitionGunFrame.GetValue(hero), 0 });
                return;
            }
            // A semantic stage survives physical bomb removal. Do not create a dummy
            // bomb or run another explosion; the existing owner path handles gameplay.
            DemolitionHeldBombs[id] = action == 2;
            var wasFire = hero.wasFire;
            _replayingDemolition = hero;
            try
            {
                hero.wasFire = false;
                DemolitionUseFire.Invoke(hero, null);
            }
            finally
            {
                hero.wasFire = wasFire;
                _replayingDemolition = null;
                DemolitionHeldBombs[id] = holding;
            }
        }

        private static IEnumerable<CodeInstruction> DemolitionStageTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var matches = 0;
            foreach (var instruction in instructions)
            {
                var method = instruction.operand as MethodInfo;
                if (method != null && method.DeclaringType == typeof(UnityEngine.Object) && method.Name == "op_Inequality")
                {
                    var load = new CodeInstruction(OpCodes.Ldarg_0, null);
                    load.labels.AddRange(instruction.labels); instruction.labels.Clear();
                    yield return load;
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = GetPatchMethod("DemolitionHasBomb");
                    matches++;
                }
                yield return instruction;
            }
            if (matches != 1) throw new System.InvalidOperationException("Could not locate DemolitionBro bomb stage check.");
        }

        private static bool DemolitionHasBomb(UnityEngine.Object bomb, UnityEngine.Object unused, DemolitionBro hero)
        {
            bool holding;
            if (!hero.IsMine && IsDemolitionPoseSession(hero))
                return DemolitionHeldBombs.TryGetValue(hero.Nid, out holding) && holding;
            return bomb != null;
        }
    }
}
