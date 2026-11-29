using System.Collections.Generic;
using UnityEngine;

namespace JotaroMod
{
    internal sealed class FrozenLegacyParticles
    {
        private readonly HashSet<ParticleEmitter> emitters = new HashSet<ParticleEmitter>();

        internal void Capture(ParticleEmitter emitter)
        {
            // Unlike emit=false, disabling simulation also holds existing rain,
            // ash and smoke particles in place without clearing their lifetime.
            if (!emitter.enabled) return;
            emitters.Add(emitter);
            emitter.enabled = false;
        }

        internal void Restore()
        {
            foreach (ParticleEmitter emitter in emitters)
                if (emitter != null) emitter.enabled = true;
            emitters.Clear();
        }
    }
}
