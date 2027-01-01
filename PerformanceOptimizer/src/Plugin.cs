using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

namespace PerformanceOptimizer
{
    public static class Plugin
    {
        private static Harmony harmony;
        internal static EffectBuffers Current;
        internal static OptimizerSettings Settings;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            Settings = UnityModManager.ModSettings.Load<OptimizerSettings>(entry) ?? new OptimizerSettings();
            entry.OnGUI = DrawSettings;
            entry.OnSaveGUI = SaveSettings;
            entry.OnToggle = Toggle;
            entry.OnUnload = Unload;
            return true;
        }

        private static void SaveSettings(UnityModManager.ModEntry entry)
        {
            UnityModManager.ModSettings.Save(Settings, entry);
        }

        private static void DrawSettings(UnityModManager.ModEntry entry)
        {
            bool particles = Settings.BloodParticles;
            bool splashes = Settings.BloodSplashes;
            bool collisions = Settings.FragmentCollisions;
            if (!Settings.Draw()) return;
            if (Current != null && particles != Settings.BloodParticles) Current.ResetParticles();
            if (Current != null && splashes != Settings.BloodSplashes) Current.ResetBatching();
            if (collisions != Settings.FragmentCollisions) FragmentQueries.Clear();
            SaveSettings(entry);
        }

        private static bool Unload(UnityModManager.ModEntry entry)
        {
            return Toggle(entry, false);
        }

        private static bool Toggle(UnityModManager.ModEntry entry, bool enabled)
        {
            if (enabled == (harmony != null)) return true;
            if (!enabled)
            {
                harmony.UnpatchAll(harmony.Id);
                harmony = null;
                Detach();
                return true;
            }

            harmony = new Harmony(entry.Info.Id);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                if (Map.MapData != null && EffectsController.instance != null)
                    Attach(EffectsController.instance);
                return true;
            }
            catch (Exception error)
            {
                // A partially installed particle patch cannot safely share padded buffers.
                entry.Logger.LogException(error);
                Toggle(entry, false);
                return false;
            }
        }

        [HarmonyPatch(typeof(EffectsController), "Start")]
        private static class SceneStart
        {
            private static void Postfix(EffectsController __instance) { Attach(__instance); }
        }

        private static void Attach(EffectsController controller)
        {
            // Only a full gameplay controller has the six matching blood emitters.
            if (controller.RedBloodParticlesBig == null || controller.RedBloodParticlesSmall == null ||
                controller.RedBloodParticlesDots == null || controller.GreenBloodParticlesBig == null ||
                controller.GreenBloodParticlesSmall == null || controller.GreenBloodParticlesDots == null) return;
            if (Current != null && Current.gameObject == controller.gameObject) return;
            Detach();
            Current = controller.gameObject.AddComponent<EffectBuffers>();
            Current.Initialize(controller);
        }

        private static void Detach()
        {
            if (Current == null) return;
            Current.Release();
            UnityEngine.Object.Destroy(Current);
            Current = null;
        }
    }

    [HarmonyPatch]
    internal static class ParticleHooks
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(ParticleCollisionAnimator), "Update", null, null);
            yield return AccessTools.Method(typeof(ParticleVapourTrailFollowAnimator), "LateUpdate", null, null);
            foreach (var m in AccessTools.GetDeclaredMethods(typeof(EffectsController)))
            {
                var args = m.GetParameters();
                switch (m.Name)
                {
                    case "CreateBloodParticlesBig":
                    case "CreateBloodParticlesSmall":
                    case "CreateBloodParticlesDots":
                        if (args.Length >= 10 && args[4].ParameterType == typeof(int))
                            yield return m;
                        break;
                    case "CreateBloodSplashEffect":
                    case "CreateBloodSmallSplashEffect":
                    case "CreateBloodTinySplashEffect":
                        yield return m;
                        break;
                }
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            bool vapour = __originalMethod.DeclaringType == typeof(ParticleVapourTrailFollowAnimator);
            int replaced = 0;
            foreach (var code in instructions)
            {
                MethodInfo m = code.operand as MethodInfo;
                string hook = null;
                if (vapour)
                {
                    if (code.opcode == OpCodes.Ldlen) hook = "Length";
                    if (m != null && m.Name == "RandomElement") hook = "Pick";
                }
                else if (m != null && m.DeclaringType == typeof(ParticleEmitter))
                {
                    if (m.Name == "get_particles") hook = "Read";
                    if (m.Name == "set_particles") hook = "Write";
                    if (m.Name == "Emit" && m.GetParameters().Length == 5)
                    {
                        // The three static blood factories take the burst count at index 4.
                        yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)4).MoveLabelsFrom(code);
                        hook = "Emit";
                    }
                }
                else if (__originalMethod.DeclaringType == typeof(EffectsController) &&
                    m != null && m.Name == "CreateEffect" && m.DeclaringType == typeof(EffectsController)
                    && m.ReturnType == typeof(Puff) && m.GetParameters().Length == 7 &&
                    m.GetParameters()[6].ParameterType == typeof(BloodColor))
                    hook = "Splash";

                if (hook != null)
                {
                    code.opcode = OpCodes.Call;
                    code.operand = AccessTools.Method(typeof(EffectBuffers), hook, null, null);
                    replaced++;
                }
                yield return code;
            }
            if (replaced == 0 || (__originalMethod.DeclaringType == typeof(ParticleCollisionAnimator) && replaced != 2)
                || (vapour && replaced != 7))
                throw new InvalidOperationException("Unexpected particle code in " + __originalMethod);
        }
    }
}
