using System;
using System.Collections.Generic;
using System.Reflection;
using BroMakerLib.Vanilla.Bros;
using HarmonyLib;
using UnityEngine;

namespace JotabroMod
{
    public sealed class TimeStopController : MonoBehaviour
    {
        private static TimeStopController current;
        private static Harmony harmony;
        private static readonly HashSet<Type> patchedTypes = new HashSet<Type>();
        private static readonly MethodInfo timeBroUseSpecial = typeof(TimeBroVanDamme).GetMethod(
            "UseSpecial", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly TimeStopState state = new TimeStopState();
        private readonly DeferredFinishTriggers finishTriggers = new DeferredFinishTriggers();
        private readonly FrozenLegacyParticles legacyParticles = new FrozenLegacyParticles();
        private readonly Dictionary<TestVanDammeAnim, Vector3> frozenPlayers = new Dictionary<TestVanDammeAnim, Vector3>();
        private float scanAt;
        private int scanIndex;
        private int frozenRevision;
        private TimeStopVisual visual;
        private AudioSource activationAudio;
        private AudioSource activationEffectAudio;
        private AudioClip[] activationClips;
        private int activationClipIndex;
        private bool audioPaused;
        private Jotabro activationOwner;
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
        internal static int LastWorldScanFrame { get; private set; }

        internal static bool CanMove(TestVanDammeAnim actor)
        {
            return current == null || current.state.CanMove(actor.GetInstanceID());
        }

        internal static bool CanActivate(TestVanDammeAnim actor)
        {
            return current == null || current.state.CanActivate(actor.GetInstanceID());
        }

        internal static bool CanEndEarly(Jotabro actor)
        {
            return current != null && current.state.CanEndEarly(actor.GetInstanceID());
        }

        internal static void EndEarly(Jotabro actor, AudioClip clip)
        {
            if (current == null || !current.state.TryEndEarly(actor.GetInstanceID())) return;
            foreach (Jotabro jotabro in FindObjectsOfType<Jotabro>()) jotabro.CancelTimeStopCast();
            if (current.visual != null) current.visual.Release(clip);
            else if (clip != null) Sound.GetInstance().PlaySoundEffect(clip, 1f, 1f);
            current.BeginRecovery();
        }

        internal static void InstallPatches()
        {
            if (harmony != null) return;
            harmony = new Harmony("gz.jotabro.time-stop");
            StandDamageProxy.Install(harmony);
            FrozenDamageFrames.Install(harmony);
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
            if (!patchedTypes.Add(type)) return;
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!method.IsAbstract && !method.ContainsGenericParameters &&
                    // Shrapnel and grenades return bool from Update; skipping
                    // those methods also pauses their movement and fuse timers.
                    (method.ReturnType == typeof(void) || method.ReturnType == typeof(bool)) &&
                    method.GetParameters().Length == 0 &&
                    (method.Name == "Update" || method.Name == "FixedUpdate" || method.Name == "LateUpdate"))
                    harmony.Patch(method, new HarmonyMethod(typeof(TimeStopController).GetMethod("AllowWorldFrame",
                        BindingFlags.Static | BindingFlags.NonPublic)), null, null, null);
            }
        }

        internal static void Begin(Jotabro caster, AudioClip[] clips, AudioClip effectClip, AudioClip releaseClip)
        {
            if (clips == null || clips.Length == 0 || effectClip == null || effectClip.length <= 0f)
            {
                Debug.LogError("Jotabro: missing activation audio on this peer.");
                return;
            }
            foreach (AudioClip clip in clips)
            {
                if (clip == null || clip.length <= 0f)
                {
                    Debug.LogError("Jotabro: incomplete activation audio sequence on this peer.");
                    return;
                }
            }
            if (current == null)
            {
                GameObject clock = new GameObject("Jotabro-TimeStop");
                clock.tag = "Unpausable";
                current = clock.AddComponent<TimeStopController>();
                current.activationAudio = JotabroAudio.Create(clock, true);
                current.activationEffectAudio = JotabroAudio.Create(clock, true);
            }
            if (!current.state.BeginCast(caster.GetInstanceID(), TimeStopWave.EffectDuration)) return;
            TimeStopShaderClock.Ensure();
            current.activationOwner = caster;
            current.activationClips = clips;
            current.activationClipIndex = 0;
            current.activationAudio.clip = clips[0];
            current.activationAudio.pitch = 1f;
            // The game's AudioListener already applies the master volume.
            current.activationAudio.volume = 1f;
            current.activationAudio.Play();
            // The voice sequence and the world-stop effect have independent tracks.
            current.activationEffectAudio.clip = effectClip;
            current.activationEffectAudio.pitch = 1f;
            current.activationEffectAudio.volume = 1f;
            current.activationEffectAudio.Play();
            Vector3 origin = caster.transform.position + Vector3.up * 8f;
            if (current.visual == null)
                current.visual = TimeStopVisual.Create(origin, TimeStopWave.EffectDuration, releaseClip,
                    caster.releaseEffectSpeed, caster.transform);
            else current.visual.BeginCast(origin, TimeStopWave.EffectDuration, releaseClip,
                caster.releaseEffectSpeed, caster.transform);
            current.RefreshFrozenWorld();
        }

        internal static void EndOwnedBy(Jotabro caster)
        {
            if (current == null) return;
            current.state.Remove(caster.GetInstanceID());
            if (current.activationOwner == caster)
            {
                current.activationAudio.Stop();
                current.activationEffectAudio.Stop();
                current.activationClips = null;
            }
            if (!current.state.Active) current.BeginRecovery();
            else current.RefreshFrozenWorld();
        }

        private void Update()
        {
            // Destroy is deferred until the end of the frame. An immediate
            // end from native hero input must not let this old clock recast.
            if (current != this) return;
            bool paused = PauseController.pauseStatus != PauseStatus.UnPaused || Time.timeScale <= 0f;
            if (paused != audioPaused)
            {
                audioPaused = paused;
                JotabroAudio.SetPaused(activationAudio, paused);
                JotabroAudio.SetPaused(activationEffectAudio, paused);
            }
            if (paused)
            {
                scanAt = Time.unscaledTime + 0.05f;
                return;
            }
            if (PollSpecials()) return;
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
            // Voice playback continues after the one-second visual unlocks the caster.
            if (activationClips != null &&
                activationClipIndex + 1 < activationClips.Length && !activationAudio.isPlaying)
            {
                activationClipIndex++;
                activationAudio.clip = activationClips[activationClipIndex];
                activationAudio.Play();
            }
            state.Advance(Time.unscaledDeltaTime);
            if (!state.Active) { BeginRecovery(); return; }
            if (state.Revision != frozenRevision) RefreshFrozenWorld();
            if (Time.unscaledTime >= scanAt)
            {
                // Keep each category's 0.25s discovery interval, but never run
                // all five global Unity queries in the same gameplay frame.
                scanAt += 0.05f;
                CaptureWorld(scanIndex);
                scanIndex = (scanIndex + 1) % 5;
            }
            if (visual != null) visual.SetState(state.IsActivating, state.Remaining);
        }

        private bool PollSpecials()
        {
            if (state.IsRecovering) return false;
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null || player.UsingBotBrain ||
                    player.controllerNum == NewChatController.ChatControlledBy) continue;
                TestVanDammeAnim hero = player.character;
                if (!hero.IsMine || !hero.IsAlive() ||
                    !(hero is Jotabro || hero is TimeBroVanDamme) ||
                    !InputReader.IsControllerPressingSpecial(player.controllerNum)) continue;
                Jotabro jotabro = hero as Jotabro;
                if (jotabro != null && state.CanEndEarly(hero.GetInstanceID()) &&
                    jotabro.TryEndTimeStop()) return true;
                if (state.IsActivating || state.CanMove(hero.GetInstanceID())) continue;
                if (jotabro != null) jotabro.TryActivateTimeStop();
                else if (hero.SpecialAmmo > 0) timeBroUseSpecial.Invoke(hero, null);
                else HeroController.FlashSpecialAmmo(hero.playerNum);
                if (state.IsActivating) break;
            }
            return false;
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
            return !TimeStopWorld.Contains(__instance);
        }

        private bool CanAct(Transform target)
        {
            if (state.IsActivating || state.IsRecovering) return false;
            // Most callbacks belong to scenery, not a bro. Reject those with a
            // hierarchy check before searching for components up every parent chain.
            // Read the live player/marker references so reparenting and newly spawned
            // teleport markers take effect immediately, without a stale owner cache.
            bool actorChild = false;
            foreach (Player player in HeroController.players)
            {
                if (player == null || player.character == null) continue;
                TestVanDammeAnim actor = player.character;
                RemoteTeleportTarget marker = actor.remoteProjectile as RemoteTeleportTarget;
                if (target.IsChildOf(actor.transform) ||
                    (marker != null && target.IsChildOf(marker.transform)))
                {
                    actorChild = true;
                    break;
                }
            }
            if (!actorChild) return false;
            TestVanDammeAnim hero = target.GetComponentInParent<TestVanDammeAnim>();
            // The flex reward's steerable teleport marker is a separate root,
            // not a child of its bro. Let it share that bro's movement permit.
            if (hero == null)
            {
                RemoteTeleportTarget teleport = target.GetComponentInParent<RemoteTeleportTarget>();
                if (teleport != null) hero = teleport.bro;
            }
            return hero != null && state.CanMove(hero.GetInstanceID());
        }

        private void LateUpdate()
        {
            foreach (KeyValuePair<TestVanDammeAnim, Vector3> player in frozenPlayers)
                if (player.Key != null)
                {
                    player.Key.SetXY(player.Value.x, player.Value.y);
                    player.Key.transform.position = player.Value;
                }
            finishTriggers.Record(state);
        }

        private void RefreshFrozenWorld()
        {
            RestoreWorld();
            CaptureWorld();
            scanAt = Time.unscaledTime + 0.05f;
            scanIndex = 0;
            frozenRevision = state.Revision;
        }

        private void CaptureWorld()
        {
            CaptureWorld(-1);
        }

        private void CaptureWorld(int category)
        {
            LastWorldScanFrame = Time.frameCount;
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
            if (category < 0 || category == 0)
            foreach (ParticleSystem system in FindObjectsOfType<ParticleSystem>())
                if (system.isPlaying && !CanAct(system.transform))
                {
                    particles.Add(system);
                    system.Pause(false);
                }
            // Broforce's legacy effects must remain part of the world freeze scan.
#pragma warning disable 0618
            if (category < 0 || category == 1)
            foreach (ParticleEmitter emitter in FindObjectsOfType<ParticleEmitter>())
                if (emitter.enabled && !CanAct(emitter.transform)) legacyParticles.Capture(emitter);
#pragma warning restore 0618
            if (category < 0 || category == 2)
            foreach (Animator animator in FindObjectsOfType<Animator>())
            {
                if (animators.ContainsKey(animator) || CanAct(animator.transform)) continue;
                animators.Add(animator, animator.speed);
                animator.speed = 0f;
            }
            if (category < 0 || category == 3)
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
            if (category < 0 || category == 4)
            foreach (Rigidbody body in FindObjectsOfType<Rigidbody>())
            {
                if (body.isKinematic || bodies.ContainsKey(body) || CanAct(body.transform)) continue;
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
            if (!state.IsRecovering) state.BeginRecovery();
            activationAudio.Stop();
            activationEffectAudio.Stop();
            visual.Release();
            RefreshFrozenWorld();
        }

        private void Finish()
        {
            foreach (Jotabro jotabro in FindObjectsOfType<Jotabro>()) jotabro.EndMookPickup();
            current = null;
            activationAudio.Stop();
            activationEffectAudio.Stop();
            RestoreWorld();
            if (visual != null) visual.Release();
            finishTriggers.Replay();
            Destroy(gameObject);
        }

        private void RestoreWorld()
        {
            frozenPlayers.Clear();
            legacyParticles.Restore();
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
            foreach (Jotabro jotabro in FindObjectsOfType<Jotabro>()) jotabro.EndMookPickup();
            if (current == this) current = null;
            FrozenDamageFrames.Reset();
            finishTriggers.Clear();
            RestoreWorld();
            if (visual != null) visual.Release();
        }
    }
}
