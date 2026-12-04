using BroMakerLib;
using BroMakerLib.Cutscenes;
using BroMakerLib.Loaders;
using BroMakerLib.Storages;
using HarmonyLib;

namespace JotabroMod
{
    [HarmonyPatch(typeof(StoredHero), "LoadBro")]
    internal static class FirstSpawnIntro
    {
        private static void Postfix(TestVanDammeAnim __result)
        {
            Jotabro jotabro = __result as Jotabro;
            if (jotabro == null || !LoadHero.playCutscene) return;

            // BroMaker 2.6.2 casts the returned hero to CustomHero, but Jotabro
            // inherits NebroM. Consume its pending intro before that cast.
            // Remove this hook when the minimum framework uses ICustomHero here.
            CustomCutsceneController.LoadHeroCutscene(
                BroMakerUtilities.GetVariantValue(jotabro.Info.Cutscene, jotabro.CurrentVariant), 0.2f, false);
            LoadHero.playCutscene = false;
        }
    }
}
