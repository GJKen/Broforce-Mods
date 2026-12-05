// #name Target Lifecycle Online Window
// #description Two-peer controlled setup, native enemy updates and read-only alert counters. Unload cleans patches and locally spawned network actors.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Networking;

public static class TargetLifecycleOnline
{
    private static readonly List<Mook> actors = new List<Mook>();
    private static readonly List<Villager> villagers = new List<Villager>();
    private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    private static bool corpse, protectedPlayers, autoKill, prepared, hidden;
    private static float since;
    private static Vector3 site;
    public static void Main()
    {
        string mode = ScriptContext.GetArg("mode", "report");
        if (mode == "prepare")
        {
            if (prepared) throw new Exception("Already prepared.");
            autoKill = TestMod.Plugin.IsAutoKillEnabled; prepared = true; TestMod.Plugin.SetAutoKillEnabled(false);
            protectedPlayers = true;
            GameObject go = new GameObject("EnemyAI.TargetOnlineGuard");
            UnityEngine.Object.DontDestroyOnLoad(go); ScriptContext.GameObjects.Add(go); go.AddComponent<Guard>();
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(PolymorphicAI), "LookForEnemy"), new HarmonyMethod(typeof(TargetLifecycleOnline), "Search"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(PolymorphicAI), "FullyAlert"), new HarmonyMethod(typeof(TargetLifecycleOnline), "Alert"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(PolymorphicAI), "GreetPlayer"), new HarmonyMethod(typeof(TargetLifecycleOnline), "Greet"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(PolymorphicAI), "RestartExclamationBubble_Networked"), new HarmonyMethod(typeof(TargetLifecycleOnline), "Bubble"));
            ScriptContext.Harmony.Patch(AccessTools.Method(typeof(PolymorphicAI), "SetMentalState"), new HarmonyMethod(typeof(TargetLifecycleOnline), "Mental"));
            foreach (MethodInfo method in new[] { typeof(TestVanDammeAnim), HeroController.players[1] == null || HeroController.players[1].character == null ? typeof(TestVanDammeAnim) : HeroController.players[1].character.GetType() }.Select(t => AccessTools.Method(t, "IsInStealthMode")).Select(m => AccessTools.Method(m.DeclaringType, "IsInStealthMode")).Distinct())
                ScriptContext.Harmony.Patch(method, new HarmonyMethod(typeof(TargetLifecycleOnline), "HidePlayer"));
            since = Time.realtimeSinceStartup; return;
        }
        if (mode == "site")
        {
            for (int r = 2; r < Map.Height - 4; r++)
                for (int c = 10; c < Map.Width - 10; c++)
                {
                    bool flat = true;
                    for (int x = c - 3; x <= c + 3; x++)
                        if (!Map.IsBlockSolid(x, r - 1) || Map.IsBlockSolid(x, r) || Map.IsBlockSolid(x, r + 1) || Map.IsBlockSolid(x, r + 2) || Map.IsBlockSolid(x, r + 3)) flat = false;
                    if (flat) { ScriptContext.Logger("SITE x=" + c * 16 + " y=" + (r * 16 + 8)); return; }
                }
            throw new Exception("No supported 7-cell platform.");
        }
        if (mode == "players" || mode == "corpse-only")
        {
            site = new Vector3(float.Parse(ScriptContext.GetArg("x")), float.Parse(ScriptContext.GetArg("y")), 0);
            if (HeroController.players[0] == null || HeroController.players[1] == null || HeroController.players[0].character == null || HeroController.players[1].character == null)
                throw new Exception("Two actual player characters required.");
            corpse = true;
            TestVanDammeAnim dead = HeroController.players[0].character;
            dead.SetPosition(site + Vector3.left * 24f); dead.health = 0; dead.actionState = ActionState.Dead; dead.enabled = false;
            dead.gameObject.SetActive(true); dead.xI = dead.yI = 0;
            TestVanDammeAnim live = HeroController.players[1].character;
            if (live.IsMine) { live.SetPosition(site + (mode == "corpse-only" ? Vector3.right * 560f : Vector3.left * 96f)); live.health = 10000; live.SetInvulnerable(120f, false); live.xI = live.yI = 0; }
            ScriptContext.Logger("PLAYERS prepared mode=" + mode + " dead=" + dead.GetType().FullName + " active=" + dead.gameObject.activeInHierarchy); return;
        }
        if (mode == "spawn")
        {
            if (Connect.IsOffline) throw new Exception("Online map required.");
            site = new Vector3(float.Parse(ScriptContext.GetArg("x")), float.Parse(ScriptContext.GetArg("y")), 0);
            GameObject prefab = InstantiationController.PrefabList.OfType<GameObject>().First(g => g.name == "ZMookBigGuy");
            if (InstantiationController.GetPrefabIndex(prefab) < 0) throw new Exception("Native prefab not registered.");
            Mook m = global::Networking.Networking.Instantiate<GameObject>(prefab, site, Quaternion.identity, true).GetComponent<Mook>(); actors.Add(m);
            global::Networking.Networking.RPC<float,float,bool,bool,bool,bool,bool>(PID.TargetAll, new RpcSignature<float,float,bool,bool,bool,bool,bool>(m.SetSpawnState), 0f,0f,false,false,false,false,false,true);
            global::Networking.Networking.RPC<PID>(PID.TargetAll, new RpcSignature<PID>(m.enemyAI.NetworkSetup), PID.MyID, true);
            ScriptContext.Logger("SPAWN nid=" + m.Nid + " owner=" + m.Owner); return;
        }
        if (mode == "hide") { hidden = true; return; }
        if (mode == "show") { hidden = false; return; }
        if (mode == "npc-spawn")
        {
            site = new Vector3(float.Parse(ScriptContext.GetArg("x")), float.Parse(ScriptContext.GetArg("y")), 0);
            GameObject prefab = InstantiationController.PrefabList.OfType<GameObject>().First(g => g.name == "Denizen1");
            if (InstantiationController.GetPrefabIndex(prefab) < 0) throw new Exception("NPC native prefab not registered.");
            Villager v = global::Networking.Networking.Instantiate<GameObject>(prefab, site, Quaternion.identity, true).GetComponent<Villager>(); villagers.Add(v);
            ScriptContext.Logger("NPC nid=" + v.Nid + " faction=" + v.playerNum); return;
        }
        if (mode == "npc-hold")
        {
            string nid = ScriptContext.GetArg("nid");
            Villager v = Map.units.OfType<Villager>().First(u => u != null && u.Nid.GameObjectID.ToString() == nid);
            v.enabled = false; v.health = 10000; v.SetInvulnerable(120f, false); v.xI = v.yI = 0;
            foreach (DisableWhenOffCamera component in v.GetComponents<DisableWhenOffCamera>()) component.enabled = false;
            foreach (Collider component in v.GetComponentsInChildren<Collider>()) component.enabled = false;
            if (ScriptContext.GetArg("x", "") != "")
            {
                Vector3 position = new Vector3(float.Parse(ScriptContext.GetArg("x")), float.Parse(ScriptContext.GetArg("y")), 0);
                v.SetXY(position.x, position.y); v.transform.position = position;
            }
            if (v.enemyAI != null) v.enemyAI.enabled = false;
            ScriptContext.Logger("NPC_HOLD nid=" + v.Nid + " faction=" + v.playerNum + " pos=" + v.X + "," + v.Y); return;
        }
        if (mode == "reset") { counts.Clear(); since = Time.realtimeSinceStartup; return; }
        if (mode == "cleanup") { Cleanup(); return; }
        ScriptContext.Logger("WINDOW seconds=" + (Time.realtimeSinceStartup - since) + " version=" + typeof(EnemyAIEnhancement.Plugin).Assembly.GetName().Version + " host=" + Connect.IsHost + " online=" + !Connect.IsOffline);
        foreach (KeyValuePair<string,int> item in counts) ScriptContext.Logger(item.Key + "=" + item.Value);
        foreach (Mook m in Map.units.OfType<Mook>().Where(m => m != null && m.GetType() == typeof(MookBigGuy)))
            ScriptContext.Logger("ACTOR nid=" + m.Nid + " owner=" + m.Owner + " mine=" + m.IsMine + " aiMine=" + m.enemyAI.IsMine + " hp=" + m.health + " pos=" + m.X + "," + m.Y + " target=" + m.enemyAI.GetSeenPlayerNum() + " state=" + m.enemyAI.mentalState + " action=" + m.enemyAI.GetActionType());
        foreach (Player p in HeroController.players.Where(p => p != null && p.character != null))
            ScriptContext.Logger("PLAYER " + p.playerNum + " hp=" + p.character.health + " state=" + p.character.actionState + " active=" + p.character.gameObject.activeInHierarchy + " exists=" + p.Exists() + " pos=" + p.character.X + "," + p.character.Y);
        foreach (Villager v in Map.units.OfType<Villager>().Where(v => v != null && v.health > 1))
            ScriptContext.Logger("NPC nid=" + v.Nid + " hp=" + v.health + " faction=" + v.playerNum + " pos=" + v.X + "," + v.Y + " held=" + !v.enabled);
    }
    public sealed class Guard : MonoBehaviour
    {
        private void Update()
        {
            if (!protectedPlayers) return;
            for (int i = 0; i < 4; i++)
            {
                Player p = HeroController.players[i];
                if (p == null || p.character == null || !p.character.IsMine || p.character.health <= 0 || corpse && i == 0) continue;
                p.character.health = 10000; p.character.SetInvulnerable(2f, false);
            }
        }
    }
    private static void Count(PolymorphicAI ai, string kind)
    {
        if (ai.GetType() != typeof(BigGuyAI)) return;
        string key = ai.GetComponent<Mook>().Nid + ":" + kind;
        int value; counts.TryGetValue(key, out value); counts[key] = value + 1;
    }
    public static void Search(PolymorphicAI __instance) { Count(__instance, "search"); }
    public static void Alert(PolymorphicAI __instance, int playerNum) { Count(__instance, "alert-target" + playerNum); }
    public static void Greet(PolymorphicAI __instance) { Count(__instance, "greet"); }
    public static void Bubble(PolymorphicAI __instance) { Count(__instance, "bubble"); }
    public static void Mental(PolymorphicAI __instance, MentalState newMentalState) { Count(__instance, "state-" + newMentalState); }
    public static bool HidePlayer(TestVanDammeAnim __instance, ref bool __result)
    {
        if (!hidden || __instance.playerNum != 1) return true;
        __result = true; return false;
    }
    private static void Cleanup()
    {
        protectedPlayers = false;
        if (prepared) { TestMod.Plugin.SetAutoKillEnabled(autoKill); prepared = false; }
        foreach (Mook m in actors.Where(m => m != null && m.IsMine).ToArray())
        {
            foreach (Projectile p in Map.projectiles.Where(p => p != null && p.IsMine && p.firedBy == m).ToArray()) p.DestroyNetworked();
            m.DestroyNetworked();
        }
        actors.Clear();
        foreach (Villager v in villagers.Where(v => v != null && v.IsMine).ToArray()) v.DestroyNetworked();
        villagers.Clear();
    }
    public static void Unload() { Cleanup(); }
}
