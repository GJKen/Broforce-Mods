using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace EnemyAIEnhancement
{
    // Observe combat geometry, never change hits, damage, timing or ownership.
    internal static class SkillThreats
    {
        private sealed class Query
        {
            internal int Source, Player, Damage, X, Y, XR, YR, Center;
        }
        private sealed class Trace
        {
            internal MonoBehaviour Source;
            internal MethodBase Method;
            internal Bounds Area;
            internal int Player, Frame;
            internal float Expires;
        }
        private static readonly Dictionary<MethodBase, Query> queries = new Dictionary<MethodBase, Query>();
        private static readonly HashSet<Assembly> discovered = new HashSet<Assembly>();
        private static readonly Dictionary<Type, FieldInfo[]> rushTimers = new Dictionary<Type, FieldInfo[]>();
        private static readonly List<Trace> traces = new List<Trace>();
        private static readonly HashSet<MonoBehaviour> effects = new HashSet<MonoBehaviour>();
        private static readonly List<Vector3> blasts = new List<Vector3>();
        internal static readonly List<Bounds> MeleeAreas = new List<Bounds>();
        internal static IList<Vector3> Blasts { get { return blasts; } }
        private static readonly FieldInfo selfDestructed = AccessTools.Field(typeof(Predabro), "selfDestructed");
        private static readonly FieldInfo flamePoints = AccessTools.Field(typeof(FlameWallExplosion), "activeGridPoints");
        private static readonly FieldInfo flamePlayer = AccessTools.Field(typeof(FlameWallExplosion), "playerNum");
        private static readonly FieldInfo flashPlayer = AccessTools.Field(typeof(FlashBangExplosion), "playerNum");
        private static Harmony harmony;
        private static readonly MethodInfo sphere = AccessTools.Method(typeof(Physics), "OverlapSphere", new[] { typeof(Vector3), typeof(float), typeof(int) }, null);
        private static readonly MethodInfo sphereCapture = AccessTools.Method(typeof(SkillThreats), "AttackSphere", null, null);

        internal static void Install(Harmony value)
        {
            harmony = value;
            queries[sphereCapture] = new Query { Source = 3, Damage = 4, Center = 0, XR = 1, YR = 1, Player = -1 };
            foreach (MethodInfo method in typeof(Map).GetMethods(BindingFlags.Static | BindingFlags.Public))
                if (method.Name == "HitUnits" || method.Name == "HitLivingUnits" || method.Name == "HitClosestUnit" ||
                    method.Name == "GetFirstUnit" || method.Name == "BurnUnitsAround_Local" || method.Name == "WhipUnits" ||
                    method.Name == "ExplodeUnits") Hook(method);
            harmony.Patch(AccessTools.Method(typeof(Predabro), "Death", null, null), null,
                new HarmonyMethod(AccessTools.Method(typeof(SkillThreats), "Register", null, null)), null, null);
            foreach (Type type in new[] { typeof(FlameWallExplosion), typeof(FlashBangExplosion) })
                harmony.Patch(AccessTools.Method(type, "Setup", null, null),
                    null, new HarmonyMethod(AccessTools.Method(typeof(SkillThreats), "Register", null, null)), null, null);
            foreach (string method in new[] { "Burn", "ForceBurn" })
                harmony.Patch(AccessTools.Method(typeof(Block), method, null, null), null,
                    new HarmonyMethod(AccessTools.Method(typeof(SkillThreats), "Register", null, null)), null, null);
        }

        private static int Index(ParameterInfo[] args, params string[] names)
        {
            for (int i = 0; i < args.Length; i++) foreach (string name in names) if (args[i].Name == name) return i;
            return -1;
        }
        private static void Hook(MethodInfo method)
        {
            if (queries.ContainsKey(method)) return;
            ParameterInfo[] p = method.GetParameters();
            Query q = new Query { Source = Index(p, "damageSender", "firedBy", "owner"), Player = Index(p, "playerNum"),
                Damage = Index(p, "damage"), X = Index(p, "x"), Y = Index(p, "y"),
                XR = Index(p, "xRange", "xr", "range"), YR = Index(p, "yRange", "yr", "range"), Center = Index(p, "center") };
            if (q.Source < 0 || !typeof(MonoBehaviour).IsAssignableFrom(p[q.Source].ParameterType) ||
                q.XR < 0 || q.YR < 0 || (q.Center < 0 && (q.X < 0 || q.Y < 0))) return;
            queries.Add(method, q);
            harmony.Patch(method, new HarmonyMethod(AccessTools.Method(typeof(SkillThreats), "Capture", null, null)), null, null, null);
        }
        private static void Discover(TestVanDammeAnim hero)
        {
            Assembly assembly = hero.GetType().Assembly;
            if (assembly == typeof(Map).Assembly) return;
            if (!discovered.Add(assembly)) return;
            // Custom combat helpers exposing the same rectangle contract join
            // automatically; this also covers detached stand/fist coordinates.
            foreach (Type type in assembly.GetTypes())
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    ParameterInfo[] p = method.GetParameters();
                    if (Index(p, "owner") >= 0 && Index(p, "center") >= 0 && Index(p, "xr") >= 0 &&
                        Index(p, "yr") >= 0 && Index(p, "damage") >= 0) Hook(method);
                    else if (Index(p, "owner") >= 0 && Index(p, "damage") >= 0 &&
                        typeof(MonoBehaviour).IsAssignableFrom(p[Index(p, "owner")].ParameterType))
                    {
                        queries[method] = new Query { Source = Index(p, "owner"), Damage = Index(p, "damage") };
                        harmony.Patch(method, null, null, new HarmonyMethod(AccessTools.Method(typeof(SkillThreats), "CaptureSpheres", null, null)), null);
                    }
                }
        }
        private static IEnumerable<CodeInstruction> CaptureSpheres(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            Query query = queries[__originalMethod];
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, sphere))
                {
                    // Preserve the exact physics query and its result; add only
                    // the attack owner and damage that the helper already has.
                    CodeInstruction owner = new CodeInstruction(OpCodes.Ldarg, (short)query.Source);
                    owner.labels.AddRange(instruction.labels); instruction.labels.Clear();
                    owner.blocks.AddRange(instruction.blocks); instruction.blocks.Clear();
                    yield return owner; yield return new CodeInstruction(OpCodes.Ldarg, (short)query.Damage);
                    instruction.operand = sphereCapture;
                }
                yield return instruction;
            }
        }
        private static Collider[] AttackSphere(Vector3 position, float radius, int mask, MonoBehaviour owner, int damage)
        {
            Capture(sphereCapture, new object[] { position, radius, mask, owner, damage });
            return Physics.OverlapSphere(position, radius, mask);
        }
        private static void Register(MonoBehaviour __instance) { effects.Add(__instance); }
        private static void Capture(MethodBase __originalMethod, object[] __args)
        {
            if (!Plugin.Enabled) return;
            Query q = queries[__originalMethod];
            MonoBehaviour source = __args[q.Source] as MonoBehaviour;
            if (source == null || q.Damage >= 0 && Convert.ToInt32(__args[q.Damage]) <= 0) return;
            Unit unit = source as Unit;
            TestVanDammeAnim attacker = unit as TestVanDammeAnim;
            float attackSpeed = unit == null ? 0f : unit.xI + (attacker == null ? 0f : attacker.xIAttackExtra);
            int player = q.Player >= 0 ? Convert.ToInt32(__args[q.Player]) : unit == null ? -1 : unit.playerNum;
            if (player < 0 && player != -10) return;
            // GetFirstUnit is also used for passive searches. Capture only an
            // active attack query, including rushes that clear usingSpecial.
            if (q.Damage < 0 && Mathf.Abs(attackSpeed) < 150f) return;
            Vector3 center = q.Center >= 0 ? (__args[q.Center] is Vector3 ? (Vector3)__args[q.Center] : (Vector3)(Vector2)__args[q.Center]) :
                new Vector3(Convert.ToSingle(__args[q.X]), Convert.ToSingle(__args[q.Y]), 0f);
            float xr = Convert.ToSingle(__args[q.XR]), yr = Convert.ToSingle(__args[q.YR]);
            if (xr < 0f || yr < 0f || xr > 512f || yr > 512f) return;
            Bounds area = new Bounds(center, new Vector3(xr * 2f + 8f, yr * 2f + 8f, 0f));
            if (unit != null)
            {
                Bounds future = Sweep(center, center + new Vector3(attackSpeed, unit.yI, 0f) * 0.25f, 0f);
                future.Expand(area.size);
                area.Encapsulate(future);
            }
            for (int i = traces.Count - 1; i >= 0; i--) if (traces[i].Expires < Time.time || traces[i].Source == null) traces.RemoveAt(i);
            Trace trace = traces.Find(delegate(Trace t) { return t.Source == source && t.Method == __originalMethod; });
            if (trace == null) { trace = new Trace { Source = source, Method = __originalMethod }; traces.Add(trace); }
            if (trace.Frame == Time.frameCount) area.Encapsulate(trace.Area);
            trace.Area = area; trace.Player = player; trace.Frame = Time.frameCount; trace.Expires = Time.time + 0.18f;
        }

        internal static bool Hostile(Unit observer, int player)
        { return GameModeController.DoesPlayerNumDamage(player, observer.playerNum); }
        internal static bool Dangerous(Grenade grenade)
        {
            GrenadeAirstrike airstrike = grenade as GrenadeAirstrike;
            if (airstrike != null) return !airstrike.callInMech && !airstrike.callInTank;
            return !(grenade is GrenadeHologram) && !(grenade is GrenaderAlienPheromones) && !(grenade is GrenadeSummonTank) &&
                (grenade.damage > 0 || grenade is GrenadeTearGas || grenade is GrenadeMolotov);
        }
        internal static bool Add(Unit observer, List<Bounds> areas, Bounds area, int player)
        {
            if (!Hostile(observer, player) || area.SqrDistance(new Vector3(observer.X, observer.Y, 0f)) > 450f * 450f) return false;
            // ExplodeUnits ignores terrain, and a large area's center may be
            // hidden while its near edge can still hit. Geometry is conservative.
            areas.Add(area); return true;
        }

        private static Bounds Sweep(Vector3 start, Vector3 end, float radius)
        {
            start.z = end.z = 0f; RaycastHit hit;
            if (Physics.Linecast(start, end, out hit, Map.groundLayer | Map.fragileLayer)) { end = hit.point; end.z = 0f; }
            Bounds area = new Bounds(start, new Vector3(radius * 2f, radius * 2f, 0f));
            area.Encapsulate(new Bounds(end, area.size)); return area;
        }
        private static Bounds MeleeArea(TestVanDammeAnim hero)
        {
            Vector3 start = new Vector3(hero.X, hero.Y + hero.height * 0.5f, 0f);
            float facing = Mathf.Sign(hero.transform.localScale.x);
            return Sweep(start, start + new Vector3((hero.xI + hero.xIAttackExtra) * 0.3f + facing * 24f,
                hero.yI * 0.3f, 0f), 24f);
        }
        private static void Grid(Unit observer, List<Bounds> areas, IEnumerable points, int player)
        {
            foreach (FlashBangPoint point in points)
            {
                Vector3 current = new Vector3(Map.GetBlockCenterX(point.collumn), Map.GetBlockCenterY(point.row), 0f);
                Vector3 next = current + new Vector3(point.directionCollumn * 32f, point.directionRow * 32f, 0f);
                Add(observer, areas, Sweep(current, next, 20f), player);
            }
        }
        internal static void Gather(Unit observer, List<Bounds> areas)
        { GatherGeometry(observer, areas, !(observer is Mookopter)); }

        internal static void GatherGeometry(Unit observer, List<Bounds> areas, bool projectiles)
        {
            blasts.Clear();
            for (int i = traces.Count - 1; i >= 0; i--)
            {
                Trace trace = traces[i];
                if (trace.Source == null || trace.Expires < Time.time || !trace.Source.gameObject.activeInHierarchy) { traces.RemoveAt(i); continue; }
                Add(observer, areas, trace.Area, trace.Player);
            }
            effects.RemoveWhere(delegate(MonoBehaviour effect) { return effect == null || !effect.gameObject.activeInHierarchy; });
            foreach (MonoBehaviour effect in effects)
            {
                if (!effect.enabled) continue;
                FlameWallExplosion flame = effect as FlameWallExplosion; FlashBangExplosion flash = effect as FlashBangExplosion;
                Block block = effect as Block;
                Predabro predator = effect as Predabro;
                if (flame != null) Grid(observer, areas, (IEnumerable)flamePoints.GetValue(flame), (int)flamePlayer.GetValue(flame));
                else if (flash != null && (flash.blindUnits || flash.damageAmount > 0)) Grid(observer, areas, flash.activeGridPoints, (int)flashPlayer.GetValue(flash));
                // Block.FixedUpdate stops RunBurnLogic on destruction; its stale timer is no damage source.
                else if (block != null && !block.destroyed && block.burnTime > 0f && (block.flamable || block.isOily))
                    Add(observer, areas, new Bounds(new Vector3(block.X, block.Y + 8f, 0f), new Vector3(32f, 32f, 0f)), 5);
                // Predabro's dead body continues its native countdown after its player slot is cleared.
                // SelfDestructRPC damages a 133px circle (150px outer range only knocks); no terrain test.
                else if (predator != null && predator.actionState == ActionState.Dead && !(bool)selfDestructed.GetValue(predator) &&
                    (observer.playerNum < 0 || Hostile(observer, predator.playerNum)))
                    blasts.Add(new Vector3(predator.X, predator.Y, 0f));
            }
            if (ProjectileController.instance != null) foreach (ProjectileReturnZone zone in ProjectileController.instance.returnZones)
                if (zone != null && zone.enabled && zone.gameObject.activeInHierarchy &&
                    (zone.life > 0f || (float)AccessTools.Field(typeof(ProjectileReturnZone), "deathGrace").GetValue(zone) > 0f))
                    Add(observer, areas, new Bounds(new Vector3(zone.X, zone.Y, 0f), new Vector3(zone.radius * 2f, zone.radius * 2f, 0f)), zone.playerNum);
            float lead = observer is Mookopter || observer is DolphLundrenSoldier ? 0.8f : Plugin.Settings.Value(observer, Enhancement.GrenadeAvoidance);
            if (Map.grenades != null) foreach (Grenade grenade in Map.grenades)
            {
                if (grenade == null || !grenade.enabled || !grenade.gameObject.activeInHierarchy || grenade.life <= 0f || !Dangerous(grenade)) continue;
                bool impact = grenade is GrenadeMolotov || grenade is GrenadeTearGas;
                if (!impact && grenade.life > lead) continue;
                float time = Mathf.Min(0.35f, grenade.life);
                Vector3 start = new Vector3(grenade.X, grenade.Y, 0f);
                Vector3 end = start + new Vector3(grenade.xI * time, grenade.yI * time - 300f * grenade.gravityM * time * time, 0f);
                float radius = Mathf.Max(20f, grenade.range * 1.5f);
                GrenadeAirstrike airstrike = grenade as GrenadeAirstrike;
                if (airstrike != null)
                {
                    // Native bombardment is a diagonal approach to the marker,
                    // not an explosion of the otherwise harmless beacon.
                    Add(observer, areas, Sweep(end + new Vector3(-160f, 160f, 0f), end + Vector3.right * 160f, 48f), grenade.playerNum);
                }
                else Add(observer, areas, Sweep(start, end, radius), grenade.playerNum);
            }
            // Combat planners score shared trajectories directly. Other ground
            // retreat consumers keep the same prediction as swept bounds.
            if (projectiles) foreach (Projectile projectile in CombatThreats.Projectiles())
            {
                if (!CombatThreats.Live(projectile)) continue;
                Vector3 start = new Vector3(projectile.X, projectile.Y, 0f);
                Add(observer, areas, Sweep(start, CombatThreats.Predict(observer, projectile, 0.3f),
                    projectile is RocketBombardment ? Mathf.Max(32f, CombatThreats.Radius(projectile)) : CombatThreats.Radius(projectile)), projectile.playerNum);
            }
            GatherMelee(observer, areas);
            areas.AddRange(MeleeAreas);
        }

        private static void GatherMelee(Unit observer, List<Bounds> areas)
        {
            MeleeAreas.Clear();
            AttackProviders.Traces.Clear();
            for (int i = 0; i < 4; i++)
            {
                if (!Targets.Available(observer.playerNum, i)) continue;
                TestVanDammeAnim hero = HeroController.players[i].character;
                bool provided = AttackProviders.Collect(i, hero, observer, areas);
                if (!provided) Discover(hero);
                bool active = CombatThreats.MeleeAttack(hero, !provided && observer is DolphLundrenSoldier);
                // These native fields count down; TestVanDammeAnim.dashTime is a start timestamp.
                FieldInfo[] timers;
                if (!rushTimers.TryGetValue(hero.GetType(), out timers))
                {
                    List<FieldInfo> fields = new List<FieldInfo>();
                    for (Type type = hero.GetType(); type != typeof(Unit); type = type.BaseType)
                        foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
                            if (field.FieldType == typeof(float) && (field.Name == "specialAttackDashTime" || field.Name == "airdashTime")) fields.Add(field);
                    timers = fields.ToArray(); rushTimers.Add(hero.GetType(), timers);
                }
                foreach (FieldInfo timer in timers) if ((float)timer.GetValue(hero) > 0f) active = true;
                if (active)
                {
                    Add(observer, MeleeAreas, MeleeArea(hero), hero.playerNum);
                }
            }
        }
        internal static float BlastClearance(Bounds body)
        { return CombatThreats.BlastClearance(body, blasts); }
        internal static void Reset() { traces.Clear(); blasts.Clear(); MeleeAreas.Clear(); AttackProviders.Reset(); }
    }
}
