using MelonLoader;
using System;
using MiniMotorwaysAP.Patches;
using MiniMotorwaysAP.Archipelago;

[assembly: MelonInfo(
    typeof(MiniMotorwaysAP.Main),
    "Mini Motorways Archipelago",
    "0.0.7",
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
            LoggerInstance.Msg("Version 0.0.7");
            LoggerInstance.Msg("================================");

            try
            {
                GameplayPatch.Apply(HarmonyInstance);
                ScorePatch.Apply(HarmonyInstance);
                CityPatch.Apply(HarmonyInstance);
                GameTickPatch.Apply(HarmonyInstance);

                ItemManager.Initialize();
                LocalServer.Start();

                LoggerInstance.Msg(
                    "Archipelago integration initialized!"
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

        public override void OnDeinitializeMelon()
        {
            LocalServer.Stop();

            LoggerInstance.Msg(
                "Archipelago server stopped."
            );
        }
    }
}