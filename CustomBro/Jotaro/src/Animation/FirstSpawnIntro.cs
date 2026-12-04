using BroMakerLib;
using BroMakerLib.Cutscenes;
using BroMakerLib.Loaders;
using BroMakerLib.Storages;
using HarmonyLib;

namespace JotaroMod
{
    [HarmonyPatch(typeof(StoredHero), "LoadBro")]
    internal static class FirstSpawnIntro
    {
        private static void Postfix(TestVanDammeAnim __result)
        {
            Jotaro jotaro = __result as Jotaro;
            if (jotaro == null || !LoadHero.playCutscene) return;

            // BroMaker 2.6.2 casts the returned hero to CustomHero, but Jotaro
            // inherits NebroM. Consume its pending intro before that cast.
            // Remove this hook when the minimum framework uses ICustomHero here.
            CustomCutsceneController.LoadHeroCutscene(
                BroMakerUtilities.GetVariantValue(jotaro.Info.Cutscene, jotaro.CurrentVariant), 0.2f, false);
            LoadHero.playCutscene = false;
        }
    }
}
