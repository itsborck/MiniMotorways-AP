using MelonLoader;
using System;
using MiniMotorwaysAP.Patches;
using MiniMotorwaysAP.Archipelago;

[assembly: MelonInfo(
    typeof(MiniMotorwaysAP.Main),
    "Mini Motorways Archipelago",
    "0.0.6",
    "itsborck"
)]

[assembly: MelonGame(
    "Dinosaur Polo Club",
    "Mini Motorways"
)]

namespace MiniMotorwaysAP
{
    public class Main : MelonMod
    {
        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("================================");
            LoggerInstance.Msg("Mini Motorways Archipelago");
            LoggerInstance.Msg("Version 0.0.6");
            LoggerInstance.Msg("================================");

            try
            {
                GameplayPatch.Apply(HarmonyInstance);
                ScorePatch.Apply(HarmonyInstance);
                CityPatch.Apply(HarmonyInstance);

                ItemManager.Initialize();

                LoggerInstance.Msg(
                    "Gameplay tracking initialized!"
                );
            }
            catch (Exception ex)
            {
                LoggerInstance.Error(ex.ToString());
            }
        }

        public override void OnSceneWasLoaded(
            int buildIndex,
            string sceneName)
        {
            LoggerInstance.Msg(
                $"Scene loaded: {sceneName}"
            );
        }
    }
}