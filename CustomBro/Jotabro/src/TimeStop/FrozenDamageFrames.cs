using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace JotabroMod
{
    internal static class FrozenDamageFrames
    {
        private static readonly FieldInfo relayUnit = typeof(DamageRelay).GetField(
            "unitLastReceivedDamage", BindingFlags.Static | BindingFlags.NonPublic);
        private static readonly FieldInfo pieceDamaged = typeof(BossPiece).GetField(
            "damagedThisFrame", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly HashSet<BossPiece> pieces = new HashSet<BossPiece>();
        private static int frame = -1;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(typeof(DamageRelay).GetMethod("Damage"), new HarmonyMethod(
                typeof(FrozenDamageFrames).GetMethod("BeforeRelayDamage", BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
            harmony.Patch(typeof(BossPiece).GetMethod("DamageInternal"), new HarmonyMethod(
                typeof(FrozenDamageFrames).GetMethod("BeforePieceDamage", BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
        }

        private static void AdvanceFrame()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            pieces.Clear();
            // Time stop skips DamageRelay.Update, including its per-frame reset.
            // Reset on the first damage call of a new frame, never per collider.
            relayUnit.SetValue(null, null);
        }

        internal static void BeforeRelayDamage()
        {
            if (!TimeStopController.Active) return;
            AdvanceFrame();
        }

        internal static void BeforePieceDamage(BossPiece __instance)
        {
            if (!TimeStopController.Active) return;
            AdvanceFrame();
            if (pieces.Add(__instance)) pieceDamaged.SetValue(__instance, false);
        }

        internal static void Reset()
        {
            frame = -1;
            pieces.Clear();
        }
    }
}
