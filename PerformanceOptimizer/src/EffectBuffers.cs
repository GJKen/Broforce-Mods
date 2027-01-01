using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PerformanceOptimizer
{
    internal sealed class EffectBuffers : MonoBehaviour
    {
        private ParticleBuffer[] buffers;
        private ParticleBuffer updating;
        private SplashBatch splashes;
        private int sampledFrame = -1;
        private bool batchSplashes;
        private float quiet;

        internal void Initialize(EffectsController fx)
        {
            buffers = new[] {
                new ParticleBuffer(fx.RedBloodParticlesBig, 3),
                new ParticleBuffer(fx.RedBloodParticlesSmall, 2),
                new ParticleBuffer(fx.RedBloodParticlesDots, 2),
                new ParticleBuffer(fx.GreenBloodParticlesBig, 3),
                new ParticleBuffer(fx.GreenBloodParticlesSmall, 2),
                new ParticleBuffer(fx.GreenBloodParticlesDots, 2)
            };
            splashes = new SplashBatch(fx);
        }

        private ParticleBuffer Find(ParticleEmitter emitter)
        {
            foreach (var b in buffers)
                if (ReferenceEquals(b.Emitter, emitter)) return b;
            return null;
        }

        private void Sample()
        {
            if (sampledFrame == Time.frameCount) return;
            sampledFrame = Time.frameCount;
            int count = 0;
            foreach (var b in buffers) count += b.Emitter.particleCount;
            if (!batchSplashes)
            {
                if (count >= 1024) { batchSplashes = true; quiet = 0f; }
                return;
            }
            quiet = count < 256 ? quiet + Time.deltaTime : 0f;
            if (quiet >= 0.1f) batchSplashes = false;
        }

        internal static Particle[] Read(ParticleEmitter emitter)
        {
            var owner = Plugin.Current;
            if (ReferenceEquals(owner, null)) return emitter.particles;
            owner.updating = null;
            var b = owner.Find(emitter);
            if (b == null) return emitter.particles;
            if (Map.MapData == null)
            {
                b.Invalidate();
                b.Published = null;
                return emitter.particles;
            }
            // Small but sustained bursts also allocate a fresh native snapshot every frame.
            // Only the decision to batch Puff objects depends on blood density.
            if (Plugin.Settings.BloodSplashes) owner.Sample();
            owner.updating = b;
            return Plugin.Settings.BloodParticles ? b.Read() : emitter.particles;
        }

        internal static void Write(ParticleEmitter emitter, Particle[] particles)
        {
            emitter.particles = particles;
            var owner = Plugin.Current;
            if (ReferenceEquals(owner, null) || owner.updating == null) return;
            if (Plugin.Settings.BloodParticles) owner.updating.Save(particles);
            owner.updating = null;
        }

        internal static void Emit(ParticleEmitter emitter, Vector3 position, Vector3 velocity, float size, float life, Color colour, int burst)
        {
            emitter.Emit(position, velocity, size, life, colour);
            if (!Plugin.Settings.BloodParticles) return;
            var owner = Plugin.Current;
            if (ReferenceEquals(owner, null)) return;
            var b = owner.Find(emitter);
            if (b != null) b.Append(position, velocity, size, life, colour, burst);
        }

        // Vapour trails sample the full input including drops that expired this frame,
        // but must never sample the padding or consume extra random numbers.
        internal static int Length(Particle[] particles)
        {
            var owner = Plugin.Current;
            if (!ReferenceEquals(owner, null))
                foreach (var b in owner.buffers)
                    if (ReferenceEquals(particles, b.Published)) return b.Length;
            return particles.Length;
        }

        internal static Particle Pick(Particle[] particles)
        {
            return particles[UnityEngine.Random.Range(0, Length(particles))];
        }

        internal static Puff Splash(Puff prefab, float x, float y, float z, float delay, Vector3 velocity, BloodColor color)
        {
            var owner = Plugin.Current;
            if (Plugin.Settings.BloodSplashes && !ReferenceEquals(owner, null) && owner.batchSplashes && owner.updating != null &&
                delay == 0f && velocity.Equals(Vector3.zero) && (color == BloodColor.Red || color == BloodColor.Green)
                && owner.splashes.TryAdd(prefab, new Vector3(x, y, z), color))
                return null; // Only the three void splash factories discard this result.
            return EffectsController.CreateEffect(prefab, x, y, z, delay, velocity, color);
        }

        [HarmonyPatch(typeof(ParticleFollowAnimator), "LateUpdate")]
        private static class Follow
        {
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(ParticleFollowAnimator __instance, ParticleAnimatorCustom ___followingParticlesAnimator,
                ParticleEmitter ___emitter, ref Particle[] ___particles)
            {
                var owner = Plugin.Current;
                if (!Plugin.Settings.BloodParticles || ReferenceEquals(owner, null)) return true;
                var previous = ___followingParticlesAnimator as ParticleFollowAnimator;
                var source = previous == null ? __instance.followingParticles : previous.followingParticles;
                var buffer = owner.Find(source);
                if (buffer == null || buffer.Published == null) return true;

                var p = ___particles = ___followingParticlesAnimator.GetParticles();
                int n = p.Length;
                while (n > 0 && p[n - 1].energy <= 0f) n--;
                float distance = __instance.followDist, scale = __instance.followSizeM;
                for (int i = 0; i < n; i++)
                {
                    Vector3 v = p[i].velocity;
                    float speed = v.magnitude;
                    if (speed > 0.00001f)
                    {
                        Vector3 offset = new Vector3(v.x / speed, v.y / speed, v.z / speed);
                        offset.x *= distance; offset.y *= distance; offset.z *= distance;
                        Vector3 q = p[i].position;
                        q.x -= offset.x; q.y -= offset.y; q.z -= offset.z;
                        p[i].position = q;
                    }
                    p[i].size *= scale;
                }
                ___emitter.particles = p;
                return false;
            }
        }

        private void LateUpdate()
        {
            if (!ReferenceEquals(Plugin.Current, this)) return;
            if (batchSplashes) Sample(); // Also leave batch mode when all emitters are empty.
            splashes.Draw();
            FragmentQueries.EndFrame();
        }

        internal void ResetBatching()
        {
            sampledFrame = -1;
            batchSplashes = false;
            quiet = 0f;
        }

        internal void ResetParticles()
        {
            updating = null;
            // Unpatching restores native Length semantics even if the last drop just died.
            FieldInfo field = AccessTools.Field(typeof(ParticleAnimatorCustom), "particles");
            foreach (var b in buffers)
            {
                var published = b.Published;
                b.Published = null;
                b.Invalidate();
                if (published == null || published.Length == b.Length || b.Emitter == null) continue;
                var animator = b.Emitter.GetComponent<ParticleCollisionAnimator>();
                if (!ReferenceEquals(field.GetValue(animator), published)) continue;
                var exact = new Particle[b.Length];
                Array.Copy(published, exact, b.Length);
                field.SetValue(animator, exact);
            }
        }

        internal void Release()
        {
            if (buffers == null) return;
            ResetParticles();
            Cleanup();
        }

        private void Cleanup()
        {
            if (splashes != null) splashes.Dispose();
            splashes = null;
            buffers = null;
            FragmentQueries.Clear();
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(Plugin.Current, this)) return;
            Plugin.Current = null;
            Cleanup();
        }
    }
}
