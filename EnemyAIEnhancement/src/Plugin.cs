using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityModManagerNet;

[assembly: AssemblyTitle("EnemyAIEnhancement")]
[assembly: AssemblyVersion("0.23.16.0")]

namespace EnemyAIEnhancement
{
    public sealed partial class Settings : UnityModManager.ModSettings
    {
        public bool RememberTargets = true;
        public bool PursueTargets = true;
        public bool AvoidGrenades = true;
        public bool ShareIntel = true;
        public bool InfantryTactics = true;
        public bool MeleeTactics = true;
        public bool HellTactics = true;
        public bool CommandTactics = true;
        public bool JetpackTactics = true;
        public bool ScoutEscape = true;
        public bool ArmedVehicles = true;
        public bool TransportTactics = true;
        public bool WormTactics = true;
        public bool BossTactics = true;
        public string SettingsLanguage = "system";

        internal bool TacticsEnabled(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Unsupported: return false;
                case EnemyKind.Scout: return ScoutEscape;
                case EnemyKind.Jetpack:
                case EnemyKind.JetpackRocket: return JetpackTactics;
                case EnemyKind.Facehugger:
                case EnemyKind.Xenomorph:
                case EnemyKind.Dog:
                case EnemyKind.Skinless:
                case EnemyKind.Brute:
                case EnemyKind.Melter:
                case EnemyKind.Mosquito: return MeleeTactics;
                case EnemyKind.Warlock:
                case EnemyKind.Boomer:
                case EnemyKind.Executioner:
                case EnemyKind.LostSoul: return HellTactics;
                case EnemyKind.Elite:
                case EnemyKind.General:
                case EnemyKind.Alarmist: return CommandTactics;
                case EnemyKind.Trooper:
                case EnemyKind.Bazooka:
                case EnemyKind.Grenadier:
                case EnemyKind.Shield:
                case EnemyKind.Suicide:
                case EnemyKind.Bruiser:
                case EnemyKind.UndeadTrooper:
                case EnemyKind.UndeadSuicide: return InfantryTactics;
                default: return false;
            }
        }

        public override void Save(UnityModManager.ModEntry entry) { Save(this, entry); }
    }

    public static class Plugin
    {
        internal const string HarmonyId = "GJKen.EnemyAIEnhancement";
        internal static Settings Settings;
        internal static bool Enabled;
        private static Harmony harmony;

        public static bool Load(UnityModManager.ModEntry entry)
        {
            try
            {
                Settings = UnityModManager.ModSettings.Load<Settings>(entry);
                bool migrate = Settings.EnemySettingsVersion < 3;
                Settings.InitializeEnemies();
                if (migrate) Settings.Save(entry);
                harmony = new Harmony(HarmonyId);
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                SkillThreats.Install(harmony);
                entry.OnToggle = Toggle;
                entry.OnUnload = Unload;
                entry.OnGUI = SettingsUI.Draw;
                entry.OnSaveGUI = delegate(UnityModManager.ModEntry mod) { Settings.Save(mod); };
                Enabled = true;
                BossHealthDisplay.Initialize();
                entry.Logger.Log("Enemy AI Enhancement " + typeof(Plugin).Assembly.GetName().Version + " loaded.");
                return true;
            }
            catch (Exception error)
            {
                Enabled = false;
                BossHealthDisplay.RestoreNativeBar();
                BossHealthDisplay.Release();
                if (harmony != null) harmony.UnpatchAll(HarmonyId);
                entry.Logger.LogException("Enemy AI initialization failed", error);
                return false;
            }
        }

        private static bool Toggle(UnityModManager.ModEntry entry, bool enabled)
        {
            Enabled = enabled;
            if (!enabled) BossHealthDisplay.RestoreNativeBar();
            Controller.Reset(true);
            if (enabled) BossHealthDisplay.Initialize();
            return true;
        }

        private static bool Unload(UnityModManager.ModEntry entry)
        {
            Enabled = false;
            BossHealthDisplay.RestoreNativeBar();
            Controller.Reset(true);
            harmony.UnpatchAll(HarmonyId);
            BossHealthDisplay.Release();
            SettingsUI.Release();
            return true;
        }

        // Small counters for runtime verification; no per-frame logging or retained game objects.
        public static string GetStatus()
        {
            int transports = VehicleController.Observations.Keys.Count(tank => tank is MookTruck || tank is MookMotorBike || tank is DrillCarrier);
            return "enabled=" + Enabled + "; tracked=" + Controller.TrackedCount +
                "; plans=" + Controller.Plans + "; searches=" + Controller.Searches +
                "; retreats=" + Controller.Retreats + "; received=" + Controller.ReceivedQueues +
                "; worms=" + WormController.Observations.Count + "; wormSelections=" + WormController.Selections + "; wormReceived=" + WormController.Received +
                "; vehicles=" + (VehicleController.Observations.Count - transports) + "; vehicleSelections=" + VehicleController.Selections + "; vehicleReceived=" + VehicleController.Received +
                "; transports=" + transports + "; transportSelections=" + TransportController.Selections + "; transportPlans=" + TransportController.Plans + "; transportReceived=" + TransportController.Received +
                "; bosses=" + BossController.Observations.Count + "; bossSelections=" + BossController.Selections + "; bossCycles=" + BossController.Cycles + "; bossReceived=" + BossController.Received;
        }
    }
}
