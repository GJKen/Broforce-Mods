// #name: Cutscene Pause Regression
// #description: Replay Jotabro's intro and verify MCP remains responsive during native cutscene pause.
// #args: action
using System;
using BroMakerLib;
using BroMakerLib.Cutscenes;
using BroMakerLib.Storages;
using UnityEngine;
using Unity_Inspector_Mod;

public static class CutscenePauseTests
{
    private static GameObject worldProbe;
    private static bool started;

    public static void Main()
    {
        string action = ScriptContext.GetArg("action", "read");
        if (action == "start")
        {
            Require(Connect.IsOffline && CutsceneController.Instance != null,
                "Enter an offline campaign level first.");
            Require(PauseController.pauseStatus == PauseStatus.UnPaused && !started,
                "Finish the current pause or test before starting.");
            StoredHero hero;
            Require(BroMakerStorage.GetStoredHeroByName("Jotabro", out hero), "Jotabro is not installed.");
            worldProbe = new GameObject("InspectorCutsceneWorldProbe");
            ScriptContext.GameObjects.Add(worldProbe);
            started = true;
            CustomCutsceneController.LoadHeroCutscene(
                BroMakerUtilities.GetVariantValue(hero.GetInfo().Cutscene, 0));
            ScriptContext.Logger("Started Jotabro intro without changing unlock progress or character settings.");
        }
        else if (action == "read")
        {
            Require(started && PauseController.pauseStatus == PauseStatus.CutscenePause,
                "Expected the test intro to be playing.");
            Require(Cutscene.CurrentCutscene != null && !Cutscene.CurrentCutscene.isFinished,
                "Expected an active native cutscene.");
            Require(CutsceneController.Instance.broIntroRoot.headingMesh.TextString == "Jotabro",
                "Expected the Jotabro portrait.");
            Require(MainThreadDispatcher.Instance.gameObject.activeInHierarchy,
                "Inspector dispatcher was deactivated by the cutscene.");
            Require(worldProbe != null && !worldProbe.activeInHierarchy,
                "The ordinary world object must remain paused.");
            ScriptContext.Logger("PASS: Jotabro CutscenePause; MCP dispatched; game world remains paused.");
        }
        else if (action == "finish") Unload();
        else throw new ArgumentException("Use start, read or finish.");
    }

    public static void Unload()
    {
        if (started && Cutscene.CurrentCutscene != null) Cutscene.CurrentCutscene.isFinished = true;
        if (worldProbe != null) UnityEngine.Object.Destroy(worldProbe);
        worldProbe = null;
        started = false;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
