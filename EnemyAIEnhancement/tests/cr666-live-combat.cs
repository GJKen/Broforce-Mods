// #name GR666 Live Combat Probe
// #description Observe map-spawned GR666 input, launcher and actual projectile creation. No fixture enemies.
// #args seconds: Observation duration, default 15
using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public class CR666LiveCombat : MonoBehaviour
{
    public static string Result = "not started";
    private static CR666LiveCombat active;
    private static Harmony probeHarmony;
    private static Action<string> log;
    private DolphLundrenSoldier body;
    private float until, nextSample;
    private int inputs, fireInputs, forcedInputs, forcedFire, superInputs, superFire, wrongFacing;
    private int attempts, rockets, airRockets, forcedRockets, closures, npcSamples, samples;
    private int previousSiege;
    private int playerHits, playerDamage, damagePulses;
    private bool injectDamage;
    private float nextDamage;
    private Vector3 start;
    private float minX, maxX, maxY;
    private float heroMinX, heroMaxX;
    private static readonly Type controller = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.BossController");

    public static void Main()
    {
        if (!Connect.IsOffline) throw new Exception("Offline game required for this combat probe");
        Unload();
        probeHarmony = ScriptContext.Harmony; log = ScriptContext.Logger;
        foreach (DolphLundrenSoldier candidate in UnityEngine.Object.FindObjectsOfType<DolphLundrenSoldier>())
            if (candidate.health > 0 && Map.units.Contains(candidate))
            {
                active = new GameObject("CR666.LiveCombatProbe").AddComponent<CR666LiveCombat>();
                active.body = candidate;
                break;
            }
        if (active == null) throw new Exception("No living map-spawned CR666");
        active.until = Time.realtimeSinceStartup + float.Parse(ScriptContext.GetArg("seconds", "15"));
        active.injectDamage = ScriptContext.GetArg("damage", "false") == "true";
        active.nextDamage = Time.realtimeSinceStartup + 1f;
        active.start = active.body.transform.position;
        active.minX = active.maxX = active.start.x;
        active.maxY = active.start.y;
        active.heroMinX = active.heroMaxX = HeroController.players[0].character.X;
        Result = "running";
        probeHarmony.Patch(AccessTools.Method(typeof(DolfLundgrenAI), "GetInput"), null,
            new HarmonyMethod(typeof(CR666LiveCombat), "Input") { priority = Priority.Last });
        probeHarmony.Patch(AccessTools.Method(typeof(DolphLundrenSoldier), "UseFire"),
            new HarmonyMethod(typeof(CR666LiveCombat), "Attempt"));
        probeHarmony.Patch(AccessTools.Method(typeof(ProjectileController), "SpawnProjectileLocally",
            new[] { typeof(Projectile), typeof(MonoBehaviour), typeof(float), typeof(float), typeof(float), typeof(float), typeof(int) }),
            null, new HarmonyMethod(typeof(CR666LiveCombat), "Spawned"));
        probeHarmony.Patch(AccessTools.Method(typeof(TestVanDammeAnim), "Damage",
            new[] { typeof(int), typeof(DamageType), typeof(float), typeof(float), typeof(int), typeof(MonoBehaviour), typeof(float), typeof(float) }),
            new HarmonyMethod(typeof(CR666LiveCombat), "BeforeDamage"), new HarmonyMethod(typeof(CR666LiveCombat), "AfterDamage"));
        log("Observing native CR666, registered=" + Map.units.Contains(active.body));
    }

    private object Memory()
    {
        IDictionary observations = (IDictionary)AccessTools.Field(controller, "Observations").GetValue(null);
        return observations.Contains(body) ? observations[body] : null;
    }

    private bool Forced()
    {
        object memory = Memory();
        object plan = memory == null ? null : AccessTools.Field(memory.GetType(), "CR666").GetValue(memory);
        return plan != null && (bool)AccessTools.Field(plan.GetType(), "Forced").GetValue(plan);
    }

    private static void Input(DolfLundgrenAI __instance, bool fire)
    {
        CR666LiveCombat p = active;
        if (p == null || __instance.GetComponent<DolphLundrenSoldier>() != p.body) return;
        p.inputs++;
        if (fire) p.fireInputs++;
        if (p.Forced()) { p.forcedInputs++; if (fire) p.forcedFire++; }
        if (__instance.actionQueue.Count > 0 && __instance.actionQueue[0].type == EnemyActionType.UseSpecial2)
        { p.superInputs++; if (fire) p.superFire++; }
    }

    private static void Attempt(DolphLundrenSoldier __instance)
    { if (active != null && active.body == __instance) active.attempts++; }

    private static void BeforeDamage(TestVanDammeAnim __instance, out int __state)
    { __state = __instance.health; }

    private static void AfterDamage(TestVanDammeAnim __instance, MonoBehaviour damageSender, int __state)
    {
        CR666LiveCombat p = active;
        if (p == null || damageSender != p.body || __instance.playerNum != 0 || __instance.health >= __state) return;
        p.playerHits++; p.playerDamage += __state - __instance.health;
    }

    private static void Spawned(MonoBehaviour FiredBy, Projectile __result)
    {
        CR666LiveCombat p = active;
        if (p == null || FiredBy != p.body || __result == null) return;
        p.rockets++;
        if (!p.body.IsOnGround()) p.airRockets++;
        if (p.Forced()) p.forcedRockets++;
    }

    private void Update()
    {
        if (body == null || Time.realtimeSinceStartup >= until) { Finish(); return; }
        if (injectDamage && damagePulses < 4 && Time.realtimeSinceStartup >= nextDamage)
        {
            body.Damage(1, DamageType.Bullet, 0f, 0f, 1, HeroController.players[0].character, body.X, body.Y);
            damagePulses++; nextDamage = Time.realtimeSinceStartup + 0.3f;
        }
        minX = Mathf.Min(minX, body.X); maxX = Mathf.Max(maxX, body.X); maxY = Mathf.Max(maxY, body.Y);
        int siege = (int)AccessTools.Field(typeof(DolphLundrenSoldier), "siegeModeFrame").GetValue(body);
        if (siege < previousSiege) closures++;
        previousSiege = siege;
        TestVanDammeAnim hero = HeroController.players[0] == null ? null : HeroController.players[0].character;
        if (hero != null) { heroMinX = Mathf.Min(heroMinX, hero.X); heroMaxX = Mathf.Max(heroMaxX, hero.X); }
        if (body.fire && hero != null && Mathf.Abs(hero.X - body.X) > 24f &&
            Mathf.Sign(hero.X - body.X) != Mathf.Sign(body.transform.localScale.x)) wrongFacing++;
        if (Time.realtimeSinceStartup < nextSample) return;
        nextSample = Time.realtimeSinceStartup + 0.1f; samples++;
        object memory = Memory();
        if (memory != null && (bool)AccessTools.Field(memory.GetType(), "Npc").GetValue(memory)) npcSamples++;
    }

    private void Finish()
    {
        Result = "inputs=" + inputs + " fire=" + fireInputs + " forced=" + forcedFire + "/" + forcedInputs +
            " super=" + superFire + "/" + superInputs + " attempts=" + attempts + " rockets=" + rockets +
            " airborneRockets=" + airRockets + " forcedRockets=" + forcedRockets + " wrongFacingFrames=" + wrongFacing +
            " launcherClosures=" + closures + " npcSamples=" + npcSamples + "/" + samples +
            " playerHits=" + playerHits + " playerDamage=" + playerDamage + " controlledDamagePulses=" + damagePulses +
            " playerTravel=" + (heroMaxX - heroMinX).ToString("F1") +
            " travelX=" + (maxX - minX).ToString("F1") + " rise=" + (maxY - start.y).ToString("F1") +
            " health=" + (body == null ? -1 : body.health);
        log(Result);
        Unload();
    }

    public static void Unload()
    {
        if (probeHarmony != null) probeHarmony.UnpatchAll(probeHarmony.Id);
        if (active != null) UnityEngine.Object.Destroy(active.gameObject);
        active = null;
    }
}
