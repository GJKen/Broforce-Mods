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
        private static TimeStopController current;
        private static Harmony harmony;
        private static readonly HashSet<MethodBase> patchedFrames = new HashSet<MethodBase>();
        private static readonly MethodInfo timeBroUseSpecial = typeof(TimeBroVanDamme).GetMethod(
            "UseSpecial", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly TimeStopState state = new TimeStopState();
        private readonly Dictionary<TestVanDammeAnim, Vector3> frozenPlayers = new Dictionary<TestVanDammeAnim, Vector3>();
        private float scanDelay;
        private int frozenRevision;
        private TimeStopVisual visual;
        private AudioSource activationAudio;
        private AudioClip[] activationClips;
        private int activationClipIndex;
        private bool audioPaused;
        private Jotaro activationOwner;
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

        internal static bool CanMove(TestVanDammeAnim actor)
        {
            return current == null || current.state.CanMove(actor.GetInstanceID());
        }

        internal static bool CanActivate(TestVanDammeAnim actor)
        {
            return current == null || current.state.CanActivate(actor.GetInstanceID());
        }

        internal static void InstallPatches()
        {
            if (harmony != null) return;
            harmony = new Harmony("gz.jotaro.time-stop");
            StandDamageProxy.Install(harmony);
            foreach (Assembly assembly in new Assembly[] { typeof(Nebro).Assembly, typeof(NebroM).Assembly })
                foreach (Type type in assembly.GetTypes())
                    if (typeof(MonoBehaviour).IsAssignableFrom(type)) PatchFrames(type);
            harmony.Patch(typeof(TimeBroVanDamme).GetMethod("TimeBroSpecialRPC",
                BindingFlags.Instance | BindingFlags.NonPublic),
                new HarmonyMethod(typeof(TimeStopController).GetMethod("HandleTimeBroSpecial",
                    BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
        }

        private static void PatchFrames(Type type)
        {
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!method.IsAbstract && !method.ContainsGenericParameters &&
                    method.ReturnType == typeof(void) && method.GetParameters().Length == 0 &&
                    (method.Name == "Update" || method.Name == "FixedUpdate" || method.Name == "LateUpdate") &&
                    patchedFrames.Add(method))
                    harmony.Patch(method, new HarmonyMethod(typeof(TimeStopController).GetMethod("AllowWorldFrame",
                        BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
            }
        }

        internal static void Begin(Jotaro caster, AudioClip[] clips, AudioClip releaseClip)
        {
            float duration = 0f;
            if (clips == null || clips.Length == 0)
            {
                Debug.LogError("Jotaro: missing activation audio on this peer.");
                return;
            }
            foreach (AudioClip clip in clips)
            {
                if (clip == null || clip.length <= 0f)
                {
                    Debug.LogError("Jotaro: incomplete activation audio sequence on this peer.");
                    return;
                }
                duration += clip.length;
            }
            if (current == null)
            {
                GameObject clock = new GameObject("Jotaro-TimeStop");
                clock.tag = "Unpausable";
                current = clock.AddComponent<TimeStopController>();
                current.activationAudio = clock.AddComponent<AudioSource>();
                current.activationAudio.playOnAwake = false;
                current.activationAudio.spatialBlend = 0f;
                current.activationAudio.dopplerLevel = 0f;
                current.activationAudio.bypassEffects = true;
            }
            if (!current.state.BeginCast(caster.GetInstanceID(), duration)) return;
            current.activationOwner = caster;
            current.activationClips = clips;
            current.activationClipIndex = 0;
            current.activationAudio.clip = clips[0];
            current.activationAudio.pitch = 1f;
            // The game's AudioListener already applies the master volume.
            current.activationAudio.volume = 1f;
            current.activationAudio.Play();
            Vector3 origin = caster.transform.position + Vector3.up * 8f;
            if (current.visual == null)
                current.visual = TimeStopVisual.Create(origin, duration, releaseClip,
                    caster.releaseEffectSpeed, caster.transform);
            else current.visual.BeginCast(origin, duration, releaseClip,
                caster.releaseEffectSpeed, caster.transform);
            current.RefreshFrozenWorld();
        }

        internal static void EndOwnedBy(Jotaro caster)
        {
            if (current == null) return;
            current.state.Remove(caster.GetInstanceID());
            if (current.activationOwner == caster) current.activationAudio.Stop();
            if (!current.state.Active) current.BeginRecovery();
            else current.RefreshFrozenWorld();
        }

        private void Update()
        {
            bool paused = PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f;
            if (paused != audioPaused)
            {
                audioPaused = paused;
                if (paused) activationAudio.Pause();
                else activationAudio.UnPause();
            }
            if (paused) return;
            if (state.IsRecovering)
            {
                // The visual owns the outro clock. Unlock only after it has
                // rendered the fully restored world, including custom speeds.
                if (visual == null || visual.RecoveryComplete)
                {
                    state.CompleteRecovery();
                    Finish();
                }
                return;
            }
            if (state.IsActivating && (activationOwner == null || !activationOwner.isActiveAndEnabled))
            {
                if (activationOwner != null) state.Remove(activationOwner.GetInstanceID());
                else { Finish(); return; }
            }
            if (state.IsActivating && activationClips != null &&
                activationClipIndex + 1 < activationClips.Length && !activationAudio.isPlaying)
            {
                activationClipIndex++;
                activationAudio.clip = activationClips[activationClipIndex];
                activationAudio.Play();
            }
            state.Advance(Time.unscaledDeltaTime);
            if (!state.Active) { BeginRecovery(); return; }
            if (state.Revision != frozenRevision) RefreshFrozenWorld();
            PollFrozenSpecials();
            scanDelay -= Time.unscaledDeltaTime;
            if (scanDelay <= 0f)
            {
                scanDelay = 0.25f;
                CaptureWorld();
            }
            if (visual != null) visual.SetState(state.IsActivating, state.Remaining);
        }

        private void PollFrozenSpecials()
        {
            if (state.IsActivating || state.IsRecovering) return;
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null || player.UsingBotBrain ||
                    player.controllerNum == NewChatController.ChatControlledBy) continue;
                TestVanDammeAnim hero = player.character;
                if (!hero.IsMine || !hero.IsAlive() || state.CanMove(hero.GetInstanceID()) ||
                    !(hero is Jotaro || hero is TimeBroVanDamme) ||
                    !InputReader.IsControllerPressingSpecial(player.controllerNum)) continue;
                Jotaro jotaro = hero as Jotaro;
                if (jotaro != null) jotaro.TryActivateTimeStop();
                else if (hero.SpecialAmmo > 0) timeBroUseSpecial.Invoke(hero, null);
                else HeroController.FlashSpecialAmmo(hero.playerNum);
                if (state.IsActivating) break;
            }
        }

        private static bool HandleTimeBroSpecial(TimeBroVanDamme __instance)
        {
            if (current == null) return true;
            // Do not run native TimeBroBoostHeroes: it would free ordinary bros.
            // The owner's ammo RPC can arrive before this activation RPC on peers,
            // including the last charge. Only the owner validates/consumes ammo.
            if ((!__instance.IsMine || __instance.SpecialAmmo > 0) &&
                current.state.RespondAsTimeBro(__instance.GetInstanceID()))
            {
                if (__instance.IsMine) __instance.SpecialAmmo--;
                Sound.GetInstance().PlaySoundEffect(__instance.soundHolder.special3Sounds, 0.7f, 1f);
                current.RefreshFrozenWorld();
            }
            return false;
        }

        private static bool AllowWorldFrame(MonoBehaviour __instance)
        {
            if (current == null) return true;
            if (current.CanAct(__instance.transform)) return true;
            return !IsWorld(__instance);
        }

        private bool CanAct(Transform target)
        {
            TestVanDammeAnim hero = target.GetComponentInParent<TestVanDammeAnim>();
            return hero != null && state.CanMove(hero.GetInstanceID());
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

        private void LateUpdate()
        {
            foreach (KeyValuePair<TestVanDammeAnim, Vector3> player in frozenPlayers)
                if (player.Key != null)
                {
                    player.Key.SetXY(player.Value.x, player.Value.y);
                    player.Key.transform.position = player.Value;
                }
        }

        private void RefreshFrozenWorld()
        {
            RestoreWorld();
            CaptureWorld();
            frozenRevision = state.Revision;
        }

        private void CaptureWorld()
        {
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null) continue;
                TestVanDammeAnim hero = player.character;
                // Include custom hero overrides, not only the game's base callbacks.
                for (Type type = hero.GetType(); type != typeof(MonoBehaviour); type = type.BaseType)
                    PatchFrames(type);
                if (!state.CanMove(hero.GetInstanceID()) && !frozenPlayers.ContainsKey(hero))
                    frozenPlayers.Add(hero, hero.transform.position);
            }
            foreach (ParticleSystem system in FindObjectsOfType<ParticleSystem>())
                if (!CanAct(system.transform) && system.isPlaying)
                {
                    particles.Add(system);
                    system.Pause(false);
                }
            foreach (Animator animator in FindObjectsOfType<Animator>())
            {
                if (CanAct(animator.transform) || animators.ContainsKey(animator)) continue;
                animators.Add(animator, animator.speed);
                animator.speed = 0f;
            }
            foreach (Animation animation in FindObjectsOfType<Animation>())
            {
                if (CanAct(animation.transform)) continue;
                foreach (AnimationState animationState in animation)
                {
                    if (animations.ContainsKey(animationState)) continue;
                    animations.Add(animationState, animationState.speed);
                    animationState.speed = 0f;
                }
            }
            foreach (Rigidbody body in FindObjectsOfType<Rigidbody>())
            {
                if (CanAct(body.transform) || body.isKinematic || bodies.ContainsKey(body)) continue;
                BodyState bodyState = new BodyState();
                bodyState.Velocity = body.velocity;
                bodyState.AngularVelocity = body.angularVelocity;
                bodies.Add(body, bodyState);
                body.isKinematic = true;
            }
        }

        private void BeginRecovery()
        {
            if (visual == null) { Finish(); return; }
            state.BeginRecovery();
            activationAudio.Stop();
            visual.Release();
            RefreshFrozenWorld();
        }

        private void Finish()
        {
            current = null;
            activationAudio.Stop();
            RestoreWorld();
            if (visual != null) visual.Release();
            Destroy(gameObject);
        }

        private void RestoreWorld()
        {
            frozenPlayers.Clear();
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
            if (current == this) current = null;
            RestoreWorld();
            if (visual != null) visual.Release();
        }
    }
}
