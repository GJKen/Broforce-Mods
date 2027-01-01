using System;
using System.Collections.Generic;
using UnityEngine;

namespace PerformanceOptimizer
{
    internal sealed class ParticleBuffer
    {
        internal readonly ParticleEmitter Emitter;
        private readonly ParticleCollisionAnimator animator;
        private readonly int rotations;
        private readonly Dictionary<int, Particle[]> pool = new Dictionary<int, Particle[]>();
        private int side;
        private Particle[] next;
        private int count;
        internal Particle[] Published;
        internal int Length;

        internal ParticleBuffer(ParticleEmitter emitter, int rotations)
        {
            Emitter = emitter;
            animator = emitter.GetComponent<ParticleCollisionAnimator>();
            this.rotations = rotations;
        }

        // Unity counts even the unused, dead tail against its 16,250 slot write limit.
        // Never shorten a native array or reserve space above that limit.
        private Particle[] Rent(int length)
        {
            int size = 16;
            while (size < length && size < 8192) size *= 2;
            if (length > 8192) size = length <= 12288 ? 12288 : 16250;
            int key = size * rotations + side;
            Particle[] buffer;
            if (!pool.TryGetValue(key, out buffer))
                pool.Add(key, buffer = new Particle[size]);
            return buffer;
        }

        internal void Invalidate() { next = null; }

        internal Particle[] Read()
        {
            Length = animator.particleCount;
            if (next == null || count != Length || Length > 16250) return Emitter.particles;
            if (count < next.Length) Array.Clear(next, count, next.Length - count);
            return next;
        }

        internal void Save(Particle[] particles)
        {
            Published = particles;
            // LateUpdate mutates the array in place. A two-stage trail can still
            // use last frame's array, so large drops rotate through three slots.
            if (Length > 16250) { Invalidate(); return; }
            side = (side + 1) % rotations;
            next = Rent(Length);
            if (Emitter.particleCount == Length)
            {
                Array.Copy(particles, next, Length);
                count = Length;
            }
            else
            {
                count = 0;
                for (int i = 0; i < Length; i++)
                    if (particles[i].energy > 0f) next[count++] = particles[i];
            }
        }

        private static byte Channel(float c) { return (byte)Mathf.Clamp((int)(c * 255f + 0.5f), 0, 255); }

        internal void Append(Vector3 position, Vector3 velocity, float size, float life, Color colour, int burst)
        {
            // Seed the mirror only when the first native drop is ours. Otherwise Read
            // must take a native snapshot to include pre-existing or external particles.
            if (next == null)
            {
                if (Emitter.particleCount != 1) return;
                next = Rent(burst);
                count = 0;
            }
            if (count >= 16250) { Invalidate(); return; }
            if (count == next.Length || (count == 0 && burst > next.Length))
            {
                Particle[] larger = Rent(count == 0 ? burst : count + 1);
                Array.Copy(next, larger, count);
                next = larger;
            }
            Particle p = new Particle();
            p.position = position;
            p.velocity = velocity;
            p.size = size;
            p.energy = p.startEnergy = life;
            // The legacy native emitter rounds channels before exposing a Particle.
            p.color = (Color)new Color32(Channel(colour.r), Channel(colour.g), Channel(colour.b), Channel(colour.a));
            next[count++] = p;
        }
    }
}
