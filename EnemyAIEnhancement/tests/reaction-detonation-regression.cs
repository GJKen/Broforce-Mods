// #name Infantry Reaction And Detonation Regression
// #description Offline real-prefab checks for discovery, immediate Fire input and native phase boundaries.
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static class ReactionDetonationRegression
{
    private static readonly Type controller = typeof(EnemyAIEnhancement.Plugin).Assembly.GetType("EnemyAIEnhancement.Controller");
    private static readonly BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
    private static Mook actor;
    private static PolymorphicAI ai;
    private static TestVanDammeAnim hero;
    private static int passed;

    public static void Main()
    {
        if (!Connect.IsOffline || !HeroController.PlayerIsAlive(0)) throw new Exception("Offline healthy player 0 required.");
        hero = HeroController.players[0].character;
        Vector3 original = hero.transform.position;
        bool invulnerable = hero.invulnerable;
        FieldInfo settingsField = AccessTools.Field(typeof(EnemyAIEnhancement.Plugin), "Settings");
        object settings = settingsField.GetValue(null);
        FieldInfo enabledField = AccessTools.Field(typeof(EnemyAIEnhancement.Plugin), "Enabled");
        object enabled = enabledField.GetValue(null);
        int column = -1, row = -1;
        for (int r = 2; r < Map.Height - 4 && column < 0; r++)
            for (int c = 7; c < Map.Width - 7 && column < 0; c++)
            {
                bool flat = true;
                for (int x = c - 6; x <= c + 6; x++)
                    for (int y = r - 1; y <= r + 3; y++)
                        if (y == r - 1 ? !Map.IsBlockSolid(x, y) : Map.IsBlockSolid(x, y)) flat = false;
                if (flat) { column = c; row = r; }
            }
        if (column < 0) throw new Exception("Need an open 13-tile platform.");
        try
        {
            passed = 0; hero.invulnerable = true;
            settingsField.SetValue(null, new EnemyAIEnhancement.Settings());
            enabledField.SetValue(null, true);
            Make(Map.Instance.activeTheme.mook, column, row);
            Target(96f); ai.SetMentalState(MentalState.Idle); ai.FullyAlert(hero.X, hero.Y, 0);
            Check(ai.actionQueue.Count == 0, "discovery removes greeting and reaction waits");
            Tick();
            Check(ai.actionQueue.Any(a => a.type == EnemyActionType.Fire) &&
                !ai.actionQueue.TakeWhile(a => a.type != EnemyActionType.Fire).Any(a => a.type == EnemyActionType.Wait),
                "visible infantry target gets Fire without a pre-shot wait");
            ActionObject recovery = ai.actionQueue.Last();
            Target(-96f); Tick();
            Check(ai.actionQueue.Contains(recovery), "native committed burst and cooldown survive a flank");
            ai.ClearActionQueue(true); Call("Forget", ai);
            Target(160f); Tick();
            Check(ai.actionQueue.Any(a => a.type == EnemyActionType.Fire) &&
                !ai.actionQueue.Any(a => a.type == EnemyActionType.Move), "clear long shot fires before pursuing");
            Cleanup();
            TestVanDammeAnim undeadPrefab = InstantiationController.PrefabList.OfType<GameObject>()
                .First(g => g.GetComponent<MookSuicideUndead>() != null).GetComponent<TestVanDammeAnim>();
            foreach (TestVanDammeAnim prefab in new[] { Map.Instance.activeTheme.mookSuicide, undeadPrefab })
            {
                Make(prefab, column, row);
                string label = actor.GetType().Name + ": ";
                ai.ClearActionQueue(true); ai.SetMentalState(MentalState.Alerted);
                Target(30f);
                Check(InputFire(), label + "inside native blast radius fires without movement or a lit fuse");
                FieldInfo fuse = AccessTools.Field(ai.GetType(), "hasLitFuse");
                FieldInfo timer = AccessTools.Field(ai.GetType(), "suicideTimer");
                fuse.SetValue(ai, true); float remaining = (float)timer.GetValue(ai);
                Target(-30f);
                Check(InputFire() && remaining == (float)timer.GetValue(ai), label + "behind and stopped fires without resetting the fuse");
                Target(48f); Check(!InputFire(), label + "outside blast radius retains the native fuse");
                Target(30f);
                FieldInfo group = AccessTools.Field(typeof(EnemyAIEnhancement.Settings), "InfantryTactics");
                object activeSettings = settingsField.GetValue(null);
                group.SetValue(activeSettings, false); Check(!InputFire(), label + "disabled group restores native input"); group.SetValue(activeSettings, true);
                enabledField.SetValue(null, false); Check(!InputFire(), label + "disabled plugin restores native input"); enabledField.SetValue(null, true);
                ai.SetOwner(new PID(200)); Check(!InputFire(), label + "AI mirror cannot request detonation"); ai.SetOwner(PID.MyID);
                actor.SetOwner(new PID(200)); Check(!InputFire(), label + "unit mirror cannot request detonation"); actor.SetOwner(PID.MyID);
                actor.beingControlledByTriggerAction = true; Check(!InputFire(), label + "story control is preserved"); actor.beingControlledByTriggerAction = false;
                actor.blindTime = 1f; Check(!InputFire(), label + "blind phase stays native"); actor.blindTime = 0f;
                int health = hero.health; hero.health = 0; Check(!InputFire(), label + "dead player does not trigger detonation"); hero.health = health;
                GameObject wall = new GameObject("ReactionDetonationWall");
                try
                {
                    wall.layer = Map.blocks[column, row - 1].gameObject.layer;
                    wall.transform.position = new Vector3(actor.X + 15f, actor.Y + 16f, 0f);
                    wall.AddComponent<BoxCollider>().size = new Vector3(4f, 32f, 8f);
                    Physics.SyncTransforms();
                    Check(!InputFire(), label + "occluded player does not trigger enhanced detonation");
                }
                finally { UnityEngine.Object.DestroyImmediate(wall); }
                fuse.SetValue(ai, false); ai.SetMentalState(MentalState.Idle);
                ai.FullyAlert(hero.X, hero.Y, 0);
                Check(!ai.actionQueue.Any(a => a.type == EnemyActionType.Wait || a.type == EnemyActionType.GreetPlayer),
                    label + "discovery starts charging without the greeting delay");
                Check(InputFire(), label + "patched native GetInput immediately requests explosion");
                Cleanup();
            }
            int offset = -3;
            foreach (TestVanDammeAnim prefab in new[] { Map.Instance.activeTheme.mookSuicide, undeadPrefab })
            {
                Make(prefab, column + offset, row); Target(30f);
                ai.SetMentalState(MentalState.Alerted);
                AccessTools.Method(actor.GetType(), "Update").Invoke(actor, null);
                Check((bool)AccessTools.Field(actor.GetType(), "exploded").GetValue(actor),
                    actor.GetType().Name + ": native unit Update executes the explosion immediately");
                Cleanup(); offset = 3;
            }
            ScriptContext.Logger("PASS " + passed + " reaction/detonation assertions; controlled native updates, not natural online combat.");
        }
        finally
        {
            Cleanup(); hero.SetPosition(original); hero.invulnerable = invulnerable;
            settingsField.SetValue(null, settings); enabledField.SetValue(null, enabled);
        }
    }

    private static void Make(TestVanDammeAnim prefab, int column, int row)
    {
        actor = UnityEngine.Object.Instantiate(prefab, new Vector3(column * 16f, row * 16f - 8f, 0f), Quaternion.identity) as Mook;
        actor.enabled = false; ai = actor.GetComponent<PolymorphicAI>();
        AccessTools.Method(actor.GetType(), "Start").Invoke(actor, null);
        actor.SetOwner(PID.MyID); ai.SetOwner(PID.MyID); ai.enabled = true;
        actor.collumn = column; actor.row = row; actor.groundHeight = actor.Y;
        actor.yI = 0f; actor.actionState = ActionState.Idle; actor.playerNum = -1;
        AccessTools.Field(typeof(PolymorphicAI), "firstFrame").SetValue(ai, false);
        actor.StopSummoningAnimation(); ai.ClearActionQueue(true);
    }
    private static void Target(float dx) { hero.SetPosition(new Vector3(actor.X + dx, actor.Y, 0f)); }
    private static object Call(string name, params object[] args) { return controller.GetMethod(name, hidden).Invoke(null, args); }
    private static void Tick()
    {
        FieldInfo seen = AccessTools.Field(typeof(PolymorphicAI), "seenEnemyNum");
        object[] args = { ai, actor, 0, true }; Call("Tick", args); seen.SetValue(ai, args[2]);
    }
    private static bool InputFire()
    {
        bool left = false, right = false, up = false, down = false, jump = false, fire = false;
        bool s1 = false, s2 = false, s3 = false, s4 = false, climb = false;
        ai.GetInput(ref left, ref right, ref up, ref down, ref jump, ref fire, ref s1, ref s2, ref s3, ref s4, ref climb);
        return fire;
    }
    private static void Cleanup()
    {
        if (actor == null) return;
        Call("Forget", ai); UnityEngine.Object.DestroyImmediate(actor.gameObject); actor = null;
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL " + message);
        passed++; ScriptContext.Logger("PASS " + message);
    }
}
