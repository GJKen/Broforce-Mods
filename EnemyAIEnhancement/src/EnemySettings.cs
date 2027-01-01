using System.Collections.Generic;

namespace EnemyAIEnhancement
{
    public sealed partial class Settings
    {
        internal const float DefaultCR666RocketWarmup = 0.2f, MaximumCR666RocketWarmup = 2f;
        public float CR666RocketWarmup = DefaultCR666RocketWarmup;
        internal const float DefaultKopterAttackCooldown = 0.35f, MaximumKopterAttackCooldown = 30f;
        internal const float DefaultKopterWarmupTime = 0.5f, MaximumKopterWarmupTime = 10f;
        internal const float DefaultKopterAttackDistance = 56f, MinimumKopterAttackDistance = 32f, MaximumKopterAttackDistance = 280f;
        internal const float DefaultKopterCloseRetreatDistance = 0f, MaximumKopterCloseRetreatDistance = 512f;
        internal const float MinimumHealthMultiplier = 0.25f, MaximumHealthMultiplier = 100f;
        public float KopterAttackCooldown = DefaultKopterAttackCooldown;
        public float KopterWarmupTime = DefaultKopterWarmupTime;
        public float KopterAttackDistance = DefaultKopterAttackDistance;
        public float KopterCloseRetreatDistance = DefaultKopterCloseRetreatDistance;
        public int EnemySettingsVersion;
        public List<EnemyOptions> Enemies = new List<EnemyOptions>();
        private readonly Dictionary<EnemyId, EnemyOptions> enemyIndex = new Dictionary<EnemyId, EnemyOptions>(EnemyIdComparer.Instance);

        internal void InitializeEnemies()
        {
            CR666RocketWarmup = float.IsNaN(CR666RocketWarmup) || float.IsInfinity(CR666RocketWarmup) ? DefaultCR666RocketWarmup :
                UnityEngine.Mathf.Clamp(CR666RocketWarmup, 0f, MaximumCR666RocketWarmup);
            if (BossBar == null) BossBar = new BossHealthStyle();
            BossBar.Normalize();
            KopterWarmupTime = float.IsNaN(KopterWarmupTime) || float.IsInfinity(KopterWarmupTime) ? DefaultKopterWarmupTime :
                UnityEngine.Mathf.Clamp(KopterWarmupTime, 0f, MaximumKopterWarmupTime);
            KopterAttackCooldown = float.IsNaN(KopterAttackCooldown) || float.IsInfinity(KopterAttackCooldown) ? DefaultKopterAttackCooldown :
                UnityEngine.Mathf.Clamp(KopterAttackCooldown, 0f, MaximumKopterAttackCooldown);
            KopterAttackDistance = float.IsNaN(KopterAttackDistance) || float.IsInfinity(KopterAttackDistance) ? DefaultKopterAttackDistance :
                UnityEngine.Mathf.Clamp(KopterAttackDistance, MinimumKopterAttackDistance, MaximumKopterAttackDistance);
            KopterCloseRetreatDistance = float.IsNaN(KopterCloseRetreatDistance) || float.IsInfinity(KopterCloseRetreatDistance) ? DefaultKopterCloseRetreatDistance :
                UnityEngine.Mathf.Clamp(KopterCloseRetreatDistance, DefaultKopterCloseRetreatDistance, MaximumKopterCloseRetreatDistance);
            if (Enemies == null) Enemies = new List<EnemyOptions>();
            enemyIndex.Clear();
            foreach (EnemyOptions options in Enemies)
            {
                options.HealthMultiplier = NormalizeHealth(options.HealthMultiplier);
                if (options.Values == null) options.Values = new List<EnhancementValue>();
                foreach (EnhancementValue value in options.Values)
                    value.Value = float.IsNaN(value.Value) || float.IsInfinity(value.Value) ? EnemyTuning.Default(options.Enemy, value.Feature) :
                        UnityEngine.Mathf.Clamp(value.Value, EnemyTuning.Minimum(options.Enemy, value.Feature), EnemyTuning.Maximum(options.Enemy, value.Feature));
                enemyIndex[options.Enemy] = options;
            }
            foreach (EnemyDefinition definition in EnemyCatalogue.All)
            {
                if (enemyIndex.ContainsKey(definition.Id)) continue;
                EnemyOptions options = new EnemyOptions { Enemy = definition.Id };
                if (EnemySettingsVersion == 0)
                {
                    bool group = definition.Group == 3 ? WormTactics : definition.Group == 4 ? BossTactics :
                        definition.Group == 5 ? (definition.Id == EnemyId.DrillCarrier || definition.Id == EnemyId.MookTruck ||
                            definition.Id == EnemyId.DumpTruck || definition.Id == EnemyId.Motorbike || definition.Id == EnemyId.MotorbikeNuclear ? TransportTactics : ArmedVehicles) :
                        TacticsEnabled(definition.LegacyKind);
                    if (!group) options.Disabled = definition.Features;
                    if (!RememberTargets) options.Disabled |= Enhancement.Memory;
                    if (!PursueTargets) options.Disabled |= Enhancement.Pursuit | Enhancement.Hover;
                    if (!AvoidGrenades) options.Disabled |= Enhancement.GrenadeAvoidance;
                    if (!ShareIntel || !RememberTargets) options.Disabled |= Enhancement.Intel | Enhancement.Coordination;
                }
                Enemies.Add(options); enemyIndex.Add(options.Enemy, options);
            }
            if (EnemySettingsVersion < 2)
            {
                EnemyOptions kopter = enemyIndex[EnemyId.Terrorkopter];
                if ((kopter.Disabled & Enhancement.Attack) != 0) kopter.Disabled |= Enhancement.Pursuit | Enhancement.Evasion;
            }
            if (EnemySettingsVersion < 3)
            {
                EnemyOptions cr666 = enemyIndex[EnemyId.CR666];
                Enhancement previous = EnemyCatalogue.ById[EnemyId.CR666].Features & ~Enhancement.Evasion;
                if ((cr666.Disabled & previous) == previous) cr666.Disabled |= Enhancement.Evasion;
            }
            EnemySettingsVersion = 3;
        }

        internal Enhancement Active(EnemyId id)
        { return ActiveFeatures(id, ~Enhancement.None); }
        private Enhancement ActiveFeatures(EnemyId id, Enhancement features)
        {
            if (enemyIndex.Count == 0) InitializeEnemies();
            EnemyDefinition definition; EnemyOptions options;
            if (!EnemyCatalogue.ById.TryGetValue(id, out definition) || !enemyIndex.TryGetValue(id, out options)) return Enhancement.None;
            Enhancement active = definition.Features & ~options.Disabled & features;
            // Avoid the constrained IDisposable call emitted by the net35 compiler on this Mono runtime.
            for (int i = 0; i < options.Values.Count; i++)
            {
                EnhancementValue value = options.Values[i];
                if (value.Value <= 0f && (active & value.Feature) != 0 && EnemyTuning.Supports(id, value.Feature)) active &= ~value.Feature;
            }
            return active;
        }
        private static float NormalizeHealth(float value)
        { return float.IsNaN(value) || float.IsInfinity(value) ? 1f : UnityEngine.Mathf.Clamp(value, MinimumHealthMultiplier, MaximumHealthMultiplier); }
        internal float HealthMultiplier(EnemyId id)
        { if (enemyIndex.Count == 0) InitializeEnemies(); EnemyOptions options; return enemyIndex.TryGetValue(id, out options) ? options.HealthMultiplier : 1f; }
        internal void SetHealthMultiplier(EnemyId id, float value)
        { if (enemyIndex.Count == 0) InitializeEnemies(); enemyIndex[id].HealthMultiplier = NormalizeHealth(value); }
        internal bool SwitchedOn(EnemyId id, Enhancement feature)
        { if (enemyIndex.Count == 0) InitializeEnemies(); return (enemyIndex[id].Disabled & feature) == 0; }
        internal float Value(EnemyId id, Enhancement feature)
        {
            if (enemyIndex.Count == 0) InitializeEnemies();
            EnemyOptions options;
            if (enemyIndex.TryGetValue(id, out options))
                for (int i = 0; i < options.Values.Count; i++)
                {
                    EnhancementValue value = options.Values[i];
                    if (value.Feature == feature) return value.Value;
                }
            return EnemyTuning.Default(id, feature);
        }
        internal float Value(Unit unit, Enhancement feature) { return Value(EnemyCatalogue.Identify(unit), feature); }
        internal void SetValue(EnemyId id, Enhancement feature, float amount)
        {
            if (enemyIndex.Count == 0) InitializeEnemies();
            if (!EnemyTuning.Supports(id, feature)) return;
            amount = UnityEngine.Mathf.Clamp(amount, EnemyTuning.Minimum(id, feature), EnemyTuning.Maximum(id, feature));
            foreach (EnhancementValue value in enemyIndex[id].Values)
                if (value.Feature == feature) { value.Value = amount; return; }
            enemyIndex[id].Values.Add(new EnhancementValue { Feature = feature, Value = amount });
        }
        internal bool Has(EnemyId id, Enhancement feature) { return ActiveFeatures(id, feature) != Enhancement.None; }
        internal void SetGroupValue(int group, Enhancement feature, float amount)
        {
            foreach (EnemyDefinition enemy in EnemyCatalogue.All)
                if (enemy.Group == group) SetValue(enemy.Id, feature, amount);
        }
        internal bool Has(Unit unit, Enhancement feature) { return Has(EnemyCatalogue.Identify(unit), feature); }
        internal bool Enabled(PolymorphicAI ai, Mook mook, Enhancement feature) { return Has(mook, feature); }
        internal bool Enabled(Unit unit, Enhancement feature) { return Has(unit, feature); }
        internal bool Any(Unit unit) { return Active(EnemyCatalogue.Identify(unit)) != Enhancement.None; }
        internal void Set(EnemyId id, Enhancement feature, bool enabled)
        {
            if (enemyIndex.Count == 0) InitializeEnemies();
            EnemyOptions options = enemyIndex[id];
            if (enabled) options.Disabled &= ~feature; else options.Disabled |= feature;
        }
    }
}
