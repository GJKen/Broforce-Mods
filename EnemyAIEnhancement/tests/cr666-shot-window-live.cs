// #name GR666 Live Shot Window Regression
// #description Controlled target transitions on a map-spawned GR666 using actual Unity rays and native UseFire.
using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

public static class CR666ShotWindowLive
{
    private static readonly Type terrain = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.CR666Terrain");
    private static readonly Type tactics = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.CR666Tactics");
    private static readonly Type controller = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossController");
    private static readonly List<Projectile> created = new List<Projectile>();
    private static DolphLundrenSoldier body;
    private static int checks;
    private static float separation;

    private static void Set(object target, string field, object value)
    { AccessTools.Field(target.GetType(), field).SetValue(target, value); }

    private static void Check(bool condition, string name)
    { if (!condition) throw new Exception(name); checks++; }

    private static bool Allowed()
    {
        Vector3 muzzle = (Vector3)AccessTools.Method(tactics, "Muzzle").Invoke(null, new object[] { body });
        bool allowed = (bool)AccessTools.Method(terrain, "Weapon").Invoke(null,
            new object[] { body, muzzle.x, muzzle.y, Mathf.Sign(body.transform.localScale.x) * 160f, 0f });
        if (!allowed)
        {
            bool window = (bool)AccessTools.Method(terrain, "ShotWindow").Invoke(null, new object[] {
                body, muzzle, Mathf.Sign(body.transform.localScale.x) * 160f, 0f, body.projectile as Rocket, Mathf.Max(1f, body.projectile.projectileSize) });
            ScriptContext.Logger("Rejected window=" + window + " body=" + body.transform.position + " muzzle=" + muzzle +
                " scale=" + body.transform.localScale + " hero=" + (HeroController.players[0].character == null ? "none" : HeroController.players[0].character.transform.position.ToString()));
            TestVanDammeAnim hero = HeroController.players[0].character;
            if (hero != null) ScriptContext.Logger("target available=" + AccessTools.Method(typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.Targets"), "Available").Invoke(null, new object[] { body.playerNum, 0 }) +
                " sight=" + AccessTools.Method(controller, "Sight").Invoke(null, new object[] { body, muzzle, new Vector3(hero.X, hero.Y, 0f) }) +
                " grounded=" + hero.IsOnGround() + " size=" + hero.width + "," + hero.height + " life=" + body.projectile.life);
        }
        return allowed;
    }

    private static void Spawned(MonoBehaviour FiredBy, Projectile __result)
    { if (FiredBy == body && __result != null) created.Add(__result); }

    private static void Attempt()
    { AccessTools.Method(typeof(DolphLundrenSoldier), "UseFire").Invoke(body, null); }

    private static void Ground(TestVanDammeAnim unit)
    {
        RaycastHit hit;
        if (!Physics.Raycast(new Vector3(unit.X, unit.Y + 2f, 0f), Vector3.down, out hit, 34f, Map.groundLayer))
            throw new Exception("No real support at requested sample site");
        unit.SetPosition(new Vector3(unit.X, hit.point.y, unit.transform.position.z));
        AccessTools.Field(typeof(TestVanDammeAnim), "groundHeight").SetValue(unit, hit.point.y);
    }

    public static void Main()
    {
        if (!Connect.IsOffline) throw new Exception("Offline game required for controlled target transitions");
        if (ScriptContext.GetArg("mode", "test") == "scan")
        {
            string floors = "";
            for (int x = int.Parse(ScriptContext.GetArg("start", "256")); x < Mathf.Min(Map.Width * 16 - 128,
                int.Parse(ScriptContext.GetArg("end", "2048"))); x += 32)
            {
                RaycastHit hit;
                if (Physics.Raycast(new Vector3(x, Map.Height * 16f + 32f, 0f), Vector3.down, out hit,
                    Map.Height * 16f + 32f, Map.groundLayer)) floors += x + "=" + hit.point.y + " ";
            }
            ScriptContext.Logger(floors); return;
        }
        body = null; checks = 0; created.Clear();
        separation = float.Parse(ScriptContext.GetArg("distance", "160"));
        foreach (DolphLundrenSoldier candidate in UnityEngine.Object.FindObjectsOfType<DolphLundrenSoldier>())
            if (candidate.health > 0 && Map.units.Contains(candidate)) { body = candidate; break; }
        if (body == null || !HeroController.PlayerIsAlive(0)) throw new Exception("Living native CR666 and player required");
        TestVanDammeAnim hero = HeroController.players[0].character;
        if (ScriptContext.GetArg("mode", "test") == "setup")
        {
            body.SetPosition(new Vector3(float.Parse(ScriptContext.GetArg("x")), float.Parse(ScriptContext.GetArg("y")), 0.1f));
            hero.SetPosition(new Vector3(body.X - separation, body.Y, hero.transform.position.z));
            body.xI = body.yI = hero.xI = hero.yI = hero.xIBlast = hero.xIAttackExtra = 0f;
            Ground(body); Ground(hero);
            AccessTools.Method(controller, "Forget").Invoke(null, new object[] { body });
            body.GetComponent<DolfLundgrenAI>().ClearActionQueue(true);
            body.GetComponent<DolfLundgrenAI>().FullyAlert(hero.X, hero.Y, 0);
            ScriptContext.Logger("Native combat sample placed on real support"); return;
        }
        Vector3 bodyPosition = body.transform.position;
        float bodyGround = (float)AccessTools.Field(typeof(TestVanDammeAnim), "groundHeight").GetValue(body);
        float heroGround = (float)AccessTools.Field(typeof(TestVanDammeAnim), "groundHeight").GetValue(hero);
        float bodyVX = body.xI, bodyVY = body.yI;
        body.SetPosition(new Vector3(float.Parse(ScriptContext.GetArg("x", body.X.ToString())),
            float.Parse(ScriptContext.GetArg("y", body.Y.ToString())), bodyPosition.z));
        body.xI = body.yI = 0f;
        Vector3 position = hero.transform.position, scale = body.transform.localScale;
        float vx = hero.xI, vy = hero.yI, blast = hero.xIBlast, extra = hero.xIAttackExtra;
        bool invulnerable = hero.invulnerable;
        IDictionary observations = (IDictionary)AccessTools.Field(controller, "Observations").GetValue(null);
        object previous = observations.Contains(body) ? observations[body] : null;
        object memory = Activator.CreateInstance(typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossObservation"), true);
        Set(memory, "Player", 0); Set(memory, "Visible", true);
        Set(memory, "Position", new Vector3(body.X - separation, body.Y, 0f));
        Set(memory, "Aim", new Vector3(body.X - separation, body.Y, 0f));
        observations[body] = memory;
        ScriptContext.Harmony.Patch(AccessTools.Method(typeof(ProjectileController), "SpawnProjectileLocally",
            new[] { typeof(Projectile), typeof(MonoBehaviour), typeof(float), typeof(float), typeof(float), typeof(float), typeof(int) }),
            null, new HarmonyMethod(typeof(CR666ShotWindowLive), "Spawned"));
        try
        {
            hero.invulnerable = false; hero.xI = hero.yI = hero.xIBlast = hero.xIAttackExtra = 0f;
            Ground(body);
            hero.SetPosition(new Vector3(body.X - separation, body.Y, position.z));
            Ground(hero);
            body.ForceFaceDirection(-1); Physics.SyncTransforms();
            Check(Allowed(), "clear current target must have a valid shot window");
            for (int i = 0; i < 8; i++) Attempt();
            Check(created.Count > 0, "valid native UseFire must actually spawn rockets");
            int validShots = created.Count;
            Set(memory, "Visible", false); Check(!Allowed(), "invisible cached target must reject"); Attempt();
            Set(memory, "Visible", true); Set(memory, "Npc", true); Check(!Allowed(), "NPC fallback must reject player fire"); Attempt();
            Set(memory, "Npc", false); observations.Remove(body); Check(!Allowed(), "missing observation must reject"); Attempt();
            observations[body] = memory;
            HeroController.players[0].character = null; Check(!Allowed(), "empty live player slot must reject"); Attempt();
            HeroController.players[0].character = hero;
            hero.SetPosition(new Vector3(body.X + separation, body.Y, position.z)); Physics.SyncTransforms();
            Check(!Allowed(), "player crossing behind muzzle must reject old direction"); Attempt();
            hero.SetPosition(new Vector3(body.X - separation, body.Y + 200f, position.z)); Physics.SyncTransforms();
            Check(!Allowed(), "player leaving horizontal trajectory must reject stale aim"); Attempt();
            hero.SetPosition(new Vector3(body.X + separation, body.Y - 128f, position.z)); Physics.SyncTransforms();
            Check(!Allowed(), "current target behind terrain must reject cached visibility"); Attempt();
            Check(created.Count == validShots, "invalid target transitions must spawn zero native rockets");
            hero.SetPosition(new Vector3(body.X - separation, body.Y, position.z)); Physics.SyncTransforms();
            Ground(hero);
            Check(Allowed(), "returning current target must restore its shot window");
            ScriptContext.Logger("PASS " + checks + " actual Unity target-window checks, valid rockets=" + validShots + ", invalid rockets=0");
        }
        finally
        {
            HeroController.players[0].character = hero;
            hero.SetPosition(position); hero.xI = vx; hero.yI = vy; hero.xIBlast = blast; hero.xIAttackExtra = extra;
            hero.invulnerable = invulnerable; body.transform.localScale = scale;
            body.SetPosition(bodyPosition); body.xI = bodyVX; body.yI = bodyVY;
            AccessTools.Field(typeof(TestVanDammeAnim), "groundHeight").SetValue(body, bodyGround);
            AccessTools.Field(typeof(TestVanDammeAnim), "groundHeight").SetValue(hero, heroGround);
            if (previous == null) observations.Remove(body); else observations[body] = previous;
            foreach (Projectile projectile in created) if (projectile != null) UnityEngine.Object.Destroy(projectile.gameObject);
            created.Clear(); ScriptContext.Harmony.UnpatchAll(ScriptContext.Harmony.Id); Physics.SyncTransforms();
        }
    }
}
