using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace PerformanceOptimizer
{
    [HarmonyPatch]
    internal static class InputBits
    {
        private static readonly string[] fields = {
            "up", "down", "left", "right", "fire", "buttonJump", "highFive", "special",
            "dashing", "holdingHighFive", "releasingHighFive"
        };

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(TestVanDammeAnim), "InputBits");
            yield return AccessTools.PropertySetter(typeof(TestVanDammeAnim), "InputBits");
        }

        // Replace only the native accessor body. Other mods' prefixes/postfixes,
        // including RocketLib's short-input replay filter, still surround it.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
            MethodBase __originalMethod, ILGenerator generator)
        {
            var original = new List<CodeInstruction>(instructions);
            var fallback = generator.DefineLabel();
            original[0].labels.Add(fallback);
            yield return new CodeInstruction(OpCodes.Ldsfld, AccessTools.Field(typeof(Plugin), "Settings"));
            yield return new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(OptimizerSettings), "InputStatePacking"));
            yield return new CodeInstruction(OpCodes.Brfalse, fallback);
            bool getter = __originalMethod.Name == "get_InputBits";
            if (getter) yield return new CodeInstruction(OpCodes.Ldc_I4_0, null);
            for (int i = 0; i < fields.Length; i++)
            {
                var field = AccessTools.Field(typeof(TestVanDammeAnim), fields[i]);
                yield return new CodeInstruction(OpCodes.Ldarg_0, null);
                if (getter)
                {
                    yield return new CodeInstruction(OpCodes.Ldfld, field);
                    yield return new CodeInstruction(OpCodes.Ldc_I4, i);
                    yield return new CodeInstruction(OpCodes.Shl, null);
                    yield return new CodeInstruction(OpCodes.Or, null);
                }
                else
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_1, null);
                    yield return new CodeInstruction(OpCodes.Ldc_I4, 1 << i);
                    yield return new CodeInstruction(OpCodes.And, null);
                    yield return new CodeInstruction(OpCodes.Ldc_I4_0, null);
                    yield return new CodeInstruction(OpCodes.Cgt_Un, null);
                    yield return new CodeInstruction(OpCodes.Stfld, field);
                }
            }
            if (getter) yield return new CodeInstruction(OpCodes.Conv_I2, null);
            yield return new CodeInstruction(OpCodes.Ret, null);
            foreach (var instruction in original) yield return instruction;
        }
    }
}
