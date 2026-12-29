using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CustomMapMultiplayer
{
    internal static partial class HarmonyDiagnostics
    {
        private static readonly FieldInfo WorldCRDeathCount = AccessTools.Field(typeof(DolphLundrenSoldier), "deathCount");
        private static readonly FieldInfo WorldCRDownTime = AccessTools.Field(typeof(DolphLundrenSoldier), "deathDownTime");
        private static readonly FieldInfo WorldCRReviveTime = AccessTools.Field(typeof(DolphLundrenSoldier), "reviveTime");
        private static readonly FieldInfo WorldCRBonusHealth = AccessTools.Field(typeof(DolphLundrenSoldier), "bonusHealth");
        private static readonly FieldInfo WorldCRReviveHealth = AccessTools.Field(typeof(DolphLundrenSoldier), "healthReviveAmount");
        private static readonly FieldInfo WorldCRGetUpQuick = AccessTools.Field(typeof(DolphLundrenSoldier), "getUpQuick");
        private static readonly FieldInfo WorldCRReviveCount = AccessTools.Field(typeof(DolfLundgrenAI), "reviveCount");
        private static readonly FieldInfo WorldCRStep = AccessTools.Field(typeof(Unit), "t");

        private static void CaptureWorldCR666(DolphLundrenSoldier body, WorldEntry entry, WorldSnapshot state)
        {
            if (body == null) return;
            state.CRDeathCount = (int)WorldCRDeathCount.GetValue(body);
            state.CRDownTime = (float)WorldCRDownTime.GetValue(body);
            state.CRReviveTime = (float)WorldCRReviveTime.GetValue(body);
            state.CRBonusHealth = (float)WorldCRBonusHealth.GetValue(body);
            state.CRReviveHealth = (int)WorldCRReviveHealth.GetValue(body);
            state.CRGetUpQuick = (bool)WorldCRGetUpQuick.GetValue(body);
            state.CRReviveCount = (int)WorldCRReviveCount.GetValue(body.GetComponent<DolfLundgrenAI>());
            state.CRUpdateClock = entry.CRUpdateClock;
            state.CRDownClock = entry.CRDownClock;
            state.CRClockReady = true;
        }

        private static bool WorldCR666Changed(WorldSnapshot a, WorldSnapshot b)
        {
            if (!a.CRClockReady && !b.CRClockReady) return false;
            if (a.CRDeathCount != b.CRDeathCount || a.CRReviveCount != b.CRReviveCount ||
                a.CRReviveHealth != b.CRReviveHealth || a.CRGetUpQuick != b.CRGetUpQuick ||
                (a.CRReviveTime > 0f) != (b.CRReviveTime > 0f)) return true;
            var elapsed = (float)(b.CRUpdateClock - a.CRUpdateClock);
            var revive = Mathf.Max(0f, a.CRReviveTime - elapsed * (a.CRGetUpQuick ? 2.5f : 1f));
            var down = a.CRDownTime + (float)(b.CRDownClock - a.CRDownClock);
            var bonus = a.CRBonusHealth - elapsed * a.CRReviveHealth * .25f;
            // Negative bonus health has no gameplay meaning; compare its live shield.
            return Mathf.Abs(Mathf.Max(0f, b.CRReviveTime) - revive) > .002f ||
                Mathf.Abs(b.CRDownTime - down) > .002f ||
                Mathf.Abs(Mathf.Max(0f, b.CRBonusHealth) - Mathf.Max(0f, bonus)) > .01f;
        }

        private static void ApplyWorldCR666(DolphLundrenSoldier body, WorldSnapshot state, float age)
        {
            if (body == null) return;
            WorldEntry entry;
            if (!WorldEntries.TryGetValue(body.Nid, out entry)) return;
            if (!state.CRClockReady)
            {
                // Compensate transit age once, then integrate actual native steps. Multiplying
                // the whole silence by the current timeScale would advance through a pause.
                var step = (float)WorldCRStep.GetValue(body);
                var transit = age * (Time.deltaTime > 0f ? step / Time.deltaTime : 0f);
                state.CRUpdateClock = entry.CRUpdateClock - transit;
                state.CRDownClock = entry.CRDownClock - (state.Health <= 0 ? transit : 0f);
                state.CRClockReady = true;
            }
            var elapsed = (float)System.Math.Max(0d, entry.CRUpdateClock - state.CRUpdateClock);
            // Replica Update must never complete a local revive or choose another escape queue.
            WorldCRDeathCount.SetValue(body, state.CRDeathCount);
            WorldCRDownTime.SetValue(body, state.CRDownTime + (float)System.Math.Max(0d, entry.CRDownClock - state.CRDownClock));
            WorldCRReviveTime.SetValue(body, state.CRReviveTime > 0f ?
                Mathf.Max(.001f, state.CRReviveTime - elapsed * (state.CRGetUpQuick ? 2.5f : 1f)) : state.CRReviveTime);
            WorldCRBonusHealth.SetValue(body, state.CRBonusHealth - elapsed * state.CRReviveHealth * .25f);
            WorldCRReviveHealth.SetValue(body, state.CRReviveHealth);
            WorldCRGetUpQuick.SetValue(body, state.CRGetUpQuick);
            WorldCRReviveCount.SetValue(body.GetComponent<DolfLundgrenAI>(), state.CRReviveCount);
            // The replica skips the native revive branch, including its local white flash.
            // Last still holds the previous packet here; LateUpdate reapplies Last itself.
            var previous = entry.Last;
            if (previous != null && previous != state && state.Health > 0 && state.CRReviveTime > 0f &&
                (previous.CRReviveTime <= 0f || previous.CRDeathCount != state.CRDeathCount))
                EffectsController.CreateWhiteFlashPop(body.X, body.Y + 12f);
        }

        private static bool WorldCR666UpdatePrefix(DolphLundrenSoldier __instance, float ___t, out WorldEntry __state)
        {
            __state = null;
            if (_worldEpoch != 0 && IsWorldSession() && IsWorldObject(__instance))
            {
                __state = RegisterWorldObject(__instance);
                // Derived Update consumes the previous t before base.Update sets this frame's t.
                __state.CRUpdateClock += ___t;
            }
            if (!IsWorldReplica(__instance)) return true;
            // Keep base animation/status updates; derived Update owns revival and AI decisions.
            var blind = __instance.blindTime;
            WorldBaseCR666Update(__instance);
            // The reverse patch bypasses Mook.Update's blind countdown transpiler.
            __state.BlindClock += blind - __instance.blindTime;
            return false;
        }

        private static void WorldCR666UpdatePostfix(DolphLundrenSoldier __instance, float ___t, WorldEntry __state)
        {
            // The down timer runs after base.Update, only while health remains non-positive.
            if (__state != null && __instance.health <= 0) __state.CRDownClock += ___t;
        }

        private static void WorldBaseCR666Update(Mook instance)
        {
            throw new NotSupportedException("GR666 base Update must be reverse patched before use.");
        }
    }
}
