using System;
using Effects;
using UnityEngine;

namespace JotabroMod
{
    internal static class TimeStopWorld
    {
        internal static bool Contains(MonoBehaviour component)
        {
            // Camera wake-up must enable unseen mooks so their first Start can
            // place them on the ground. Their action callbacks still freeze.
            if (component is DisableWhenOffCamera) return false;
            if (component is BroforceObject || component is IPoolableEffect || component is Map ||
                component is WildLife || component is HeroLevelEnterPortal || component is HeroLevelExitPortal ||
                component is HellEndPortal || component is HellPortal || component is HellPortalLightning ||
                component is HeroPortalVisuals || component is WarlockPortal || component is WarlockPortalController ||
                component is SatanForceField || component is FireSpawner || component is SmokeEmitter ||
                component is LaserBeam || component is LaserBeamVisuals || component is WeatherController ||
                component is ScrollUvs || component is WallOfGuns) return true;
            if (component.GetComponentInParent<BroforceObject>() != null ||
                component.GetComponentInParent<HellEndPortal>() != null ||
                component.GetComponentInParent<HeroPortalVisuals>() != null ||
                component.GetComponentInParent<WarlockPortal>() != null ||
                component.GetComponentInParent<SatanForceField>() != null ||
                component.GetComponentInParent<LaserBeam>() != null ||
                component.GetComponentInParent<WallOfGuns>() != null) return true;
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
    }
}
