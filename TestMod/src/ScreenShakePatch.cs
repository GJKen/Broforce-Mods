using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace TestMod
{
    [HarmonyPatch]
    internal static class ScreenShakePatch
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(SortOfFollow)))
                if (method.Name == "Shake" || method.Name == "LateUpdate")
                    yield return method;
        }

        [HarmonyPrefix]
        private static void ClearDisabledShake(ref float ___shakeM)
        {
            // Clear an existing impulse as well as suppressing new impulses at zero.
            if (Plugin.IsScreenShakeControlEnabled && Plugin.ScreenShakeAmount == 0f)
                ___shakeM = 0f;
        }

        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> OverrideShakeAmount(
            IEnumerable<CodeInstruction> instructions)
        {
            var nativeAmount = AccessTools.Field(typeof(PlayerOptions), "cameraShakeAmount");
            var resolveAmount = typeof(ScreenShakePatch).GetMethod("ResolveAmount",
                BindingFlags.NonPublic | BindingFlags.Static);
            var replacements = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldfld && nativeAmount.Equals(instruction.operand))
                {
                    // Keep the PlayerOptions instance on the stack and preserve labels/blocks.
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = resolveAmount;
                    replacements++;
                }
                yield return instruction;
            }
            if (replacements == 0)
                throw new InvalidOperationException("Screen shake patch found no cameraShakeAmount reads.");
        }

        private static float ResolveAmount(PlayerOptions options)
        {
            // Native menus restore low shake values. Override only camera reads so their
            // writes and saved native preferences remain independent of the Mod setting.
            return Plugin.IsScreenShakeControlEnabled ? Plugin.ScreenShakeAmount : options.cameraShakeAmount;
        }
    }
}
