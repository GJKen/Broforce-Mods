using HarmonyLib;
using UnityEngine;

namespace BroforceBugFix
{
    internal static class BroCeasarAudioFix
    {
        private const string HarmonyId = "GJKen.BroforceBugFix.BroCeasarAudio";
        private static Harmony _harmony;

        internal static void Apply()
        {
            if (_harmony != null) return;
            var harmony = new Harmony(HarmonyId);
            harmony.Patch(AccessTools.DeclaredMethod(typeof(BroCeasar), "RunFiring", null, null),
                null, new HarmonyMethod(typeof(BroCeasarAudioFix), "Postfix", null), null, null);
            _harmony = harmony;
            Plugin.Log("Bro Caesar audio fix enabled.");
        }

        internal static void Remove()
        {
            if (_harmony == null) return;
            _harmony.UnpatchAll(HarmonyId);
            _harmony = null;
            Plugin.Log("Bro Caesar audio fix disabled.");
        }

        private static void Postfix(BroCeasar __instance, AudioSource ___miniGunAudio,
            AudioClip ___miniGunSoundSpinning, AudioClip ___miniGunSoundWindDown)
        {
            if (__instance.GetType() != typeof(BroCeasar) || __instance.health <= 0 ||
                __instance.fire || __instance.special) return;
            if (!___miniGunAudio.isPlaying || !___miniGunAudio.loop ||
                ___miniGunAudio.clip != ___miniGunSoundSpinning) return;
            // Native RunGun clears fire and wasFire after the skill boost,
            // so RunFiring can miss the release edge and leave the spin loop running.
            ___miniGunAudio.clip = ___miniGunSoundWindDown;
            ___miniGunAudio.loop = false;
            ___miniGunAudio.Play();
        }
    }
}
