using System;
using System.Collections.Generic;
using System.Reflection;
using BroMakerLib.Vanilla.Bros;
using Effects;
using HarmonyLib;
using UnityEngine;

namespace JotaroMod
{
    public sealed class TimeStopController : MonoBehaviour
    {
        public const float Duration = 5f;
        private static TimeStopController current;
        private static bool patchesInstalled;
        private Jotaro owner;
        private float remaining;
        private float scanDelay;
        private TimeStopVisual visual;
        private readonly HashSet<ParticleSystem> particles = new HashSet<ParticleSystem>();
        private readonly Dictionary<Animator, float> animators = new Dictionary<Animator, float>();
        private readonly Dictionary<AnimationState, float> animations = new Dictionary<AnimationState, float>();
        private readonly Dictionary<Rigidbody, BodyState> bodies = new Dictionary<Rigidbody, BodyState>();

        private struct BodyState
        {
            public Vector3 Velocity;
            public Vector3 AngularVelocity;
        }

        public static bool Active { get { return current != null; } }

        internal static void InstallPatches()
        {
            if (patchesInstalled) return;
            Harmony harmony = new Harmony("gz.jotaro.time-stop");
            HarmonyMethod prefix = new HarmonyMethod(typeof(TimeStopController).GetMethod("AllowWorldFrame",
                BindingFlags.Static | BindingFlags.NonPublic));
            // Patch the game and BroMaker's native wrappers, including inherited
            // callbacks. Input, UI, cameras and transport keep their own clocks.
            foreach (Assembly assembly in new Assembly[] { typeof(Nebro).Assembly, typeof(NebroM).Assembly })
            {
                foreach (Type type in assembly.GetTypes())
                {
                    if (!typeof(MonoBehaviour).IsAssignableFrom(type)) continue;
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance |
                        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (!method.IsAbstract && !method.ContainsGenericParameters &&
                            method.ReturnType == typeof(void) && method.GetParameters().Length == 0 &&
                            (method.Name == "Update" || method.Name == "FixedUpdate" || method.Name == "LateUpdate"))
                            harmony.Patch(method, prefix, null, null, null);
                    }
                }
            }
            patchesInstalled = true;
        }

        internal static void Begin(Jotaro caster)
        {
            GameObject clock = new GameObject("Jotaro-TimeStop");
            clock.tag = "Unpausable";
            TimeStopController stop = clock.AddComponent<TimeStopController>();
            stop.owner = caster;
            stop.remaining = Duration;
            current = stop;
            stop.CaptureWorld();
            stop.visual = TimeStopVisual.Create(caster.transform.position + Vector3.up * 8f);
        }

        internal static void EndOwnedBy(Jotaro caster)
        {
            if (current != null && current.owner == caster) current.Finish();
        }

        private void Update()
        {
            // Broforce's pause menu temporarily deactivates the hero objects.
            if (PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f) return;
            if (owner == null || !owner.isActiveAndEnabled || owner.health <= 0)
            {
                Finish();
                return;
            }
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f)
            {
                Finish();
                return;
            }
            scanDelay -= Time.unscaledDeltaTime;
            if (scanDelay <= 0f)
            {
                scanDelay = 0.25f;
                CaptureWorld();
            }
            if (visual != null) visual.SetRemaining(remaining);
        }

        private static bool AllowWorldFrame(MonoBehaviour __instance)
        {
            if (current == null) return true;
            if (current.IsCaster(__instance.transform)) return true;
            if (__instance is DistortionGrow && __instance.GetComponent<TimeStopPulse>() != null) return true;
            return !IsWorld(__instance);
        }

        private bool IsCaster(Transform target)
        {
            return owner != null && (target == owner.transform || target.IsChildOf(owner.transform));
        }

        private static bool IsWorld(MonoBehaviour component)
        {
            if (component is BroforceObject || component is IPoolableEffect || component is Map) return true;
            if (component.GetComponentInParent<BroforceObject>() != null) return true;
            string name = component.GetType().Name;
            return name.StartsWith("Boss", StringComparison.Ordinal) ||
                name.StartsWith("Mook", StringComparison.Ordinal) ||
                name.StartsWith("Shrapnel", StringComparison.Ordinal) ||
                name.StartsWith("Doodad", StringComparison.Ordinal) ||
                name.StartsWith("Gib", StringComparison.Ordinal) ||
                name.StartsWith("Tree", StringComparison.Ordinal) ||
                name.StartsWith("Particle", StringComparison.Ordinal) ||
                name.StartsWith("Animated", StringComparison.Ordinal) ||
                name.StartsWith("Trigger", StringComparison.Ordinal) ||
                name.StartsWith("Explosion", StringComparison.Ordinal);
        }

        private void CaptureWorld()
        {
            foreach (ParticleSystem system in FindObjectsOfType<ParticleSystem>())
            {
                if (!IsCaster(system.transform) && system.isPlaying)
                {
                    particles.Add(system);
                    system.Pause(false);
                }
            }
            foreach (Animator animator in FindObjectsOfType<Animator>())
            {
                if (IsCaster(animator.transform) || animators.ContainsKey(animator)) continue;
                animators.Add(animator, animator.speed);
                animator.speed = 0f;
            }
            foreach (Animation animation in FindObjectsOfType<Animation>())
            {
                if (IsCaster(animation.transform)) continue;
                foreach (AnimationState state in animation)
                {
                    if (animations.ContainsKey(state)) continue;
                    animations.Add(state, state.speed);
                    state.speed = 0f;
                }
            }
            foreach (Rigidbody body in FindObjectsOfType<Rigidbody>())
            {
                if (IsCaster(body.transform) || body.isKinematic || bodies.ContainsKey(body)) continue;
                BodyState state = new BodyState();
                state.Velocity = body.velocity;
                state.AngularVelocity = body.angularVelocity;
                bodies.Add(body, state);
                body.isKinematic = true;
            }
        }

        private void Finish()
        {
            RestoreWorld();
            if (visual != null) visual.Release();
            Destroy(gameObject);
        }

        private void RestoreWorld()
        {
            if (current == this) current = null;
            foreach (ParticleSystem system in particles)
                if (system != null && system.isPaused) system.Play(false);
            particles.Clear();
            foreach (KeyValuePair<Animator, float> item in animators)
                if (item.Key != null) item.Key.speed = item.Value;
            animators.Clear();
            foreach (KeyValuePair<AnimationState, float> item in animations)
                if (item.Key != null) item.Key.speed = item.Value;
            animations.Clear();
            foreach (KeyValuePair<Rigidbody, BodyState> item in bodies)
            {
                if (item.Key == null) continue;
                item.Key.isKinematic = false;
                item.Key.velocity = item.Value.Velocity;
                item.Key.angularVelocity = item.Value.AngularVelocity;
            }
            bodies.Clear();
        }

        private void OnDisable()
        {
            RestoreWorld();
            if (visual != null) visual.Release();
        }
    }
}
