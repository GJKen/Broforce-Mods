using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace BroforceBugFix
{
    internal static class ThrowAnimationReleaseFix
    {
        private const string HarmonyId = "GJKen.BroforceBugFix.ThrowAnimationRelease";
        private static readonly HashSet<TestVanDammeAnim> Released = new HashSet<TestVanDammeAnim>();
        private static readonly Action<TestVanDammeAnim> UseSpecial =
            AccessTools.MethodDelegate<Action<TestVanDammeAnim>>(
                AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "UseSpecial", null, null), null, true, null);
        private static readonly Action<TestVanDammeAnim> UsePockettedSpecial =
            AccessTools.MethodDelegate<Action<TestVanDammeAnim>>(
                AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "UsePockettedSpecial", null, null), null, true, null);
        private static Harmony _harmony;

        internal static void Apply()
        {
            if (_harmony != null) return;
            var harmony = new Harmony(HarmonyId);
            _harmony = harmony;
            try
            {
                var transpiler = new HarmonyMethod(typeof(ThrowAnimationReleaseFix), "Transpile", null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "AnimateSpecial", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "AnimatePockettedSpecial", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(BroBase), "AnimatePockettedSpecial", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(LeeBroxmas), "AnimateSpecial4Frame", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(LeeBroxmas), "AnimateSpecial6Frame", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(Brochete), "AnimateSpecial4Frame", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(Brochete), "AnimateSpecial6Frame", null, null),
                    null, null, transpiler, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(ColJamesBrodock), "AnimateSpecial", null, null),
                    null, null, transpiler, null);
                var reset = new HarmonyMethod(typeof(ThrowAnimationReleaseFix), "ResetRelease", null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "IncreaseFrame", null, null),
                    reset, null, null, null);
                harmony.Patch(AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "OnDestroy", null, null),
                    reset, null, null, null);
            }
            catch
            {
                Remove();
                throw;
            }
            Plugin.Log("Throw animation release fix enabled.");
        }

        internal static void Remove()
        {
            if (_harmony == null) return;
            _harmony.UnpatchAll(HarmonyId);
            _harmony = null;
            Released.Clear();
            Plugin.Log("Throw animation release fix disabled.");
        }

        private static IEnumerable<CodeInstruction> Transpile(IEnumerable<CodeInstruction> instructions)
        {
            var special = AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "UseSpecial", null, null);
            var pocket = AccessTools.DeclaredMethod(typeof(TestVanDammeAnim), "UsePockettedSpecial", null, null);
            var guardedSpecial = AccessTools.DeclaredMethod(typeof(ThrowAnimationReleaseFix), "ReleaseSpecial", null, null);
            var guardedPocket = AccessTools.DeclaredMethod(typeof(ThrowAnimationReleaseFix), "ReleasePockettedSpecial", null, null);
            int replacements = 0;
            foreach (var instruction in instructions)
            {
                var method = instruction.operand as MethodInfo;
                if ((instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call) && method != null &&
                    (method.GetBaseDefinition() == special || method.GetBaseDefinition() == pocket))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = method.GetBaseDefinition() == special ? guardedSpecial : guardedPocket;
                    replacements++;
                }
                yield return instruction;
            }
            if (replacements == 0)
                throw new InvalidOperationException("No native throw release call found in the animation method.");
        }

        private static void ReleaseSpecial(TestVanDammeAnim character)
        {
            if (Released.Add(character)) UseSpecial(character);
        }

        private static void ReleasePockettedSpecial(TestVanDammeAnim character)
        {
            if (Released.Add(character)) UsePockettedSpecial(character);
        }

        private static void ResetRelease(TestVanDammeAnim __instance)
        {
            // Broforce redraws the current animation from StartDucking/ChangeFrame,
            // repeating release side effects. Retire this fix when native draws no
            // longer repeat releases. Real animation advancement permits the next release.
            Released.Remove(__instance);
        }
    }
}
