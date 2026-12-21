using System;
using MelonLoader;
using MiniMotorwaysAP.Archipelago;
using MiniMotorwaysAP.Patches;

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
            try
            {
                ApplyPatches();

                ItemManager.Initialize();
                LocalServer.Start();

                LoggerInstance.Msg(
                    "[AP] Integration initialized."
                );
            }
            catch (Exception ex)
            {
                LoggerInstance.Error(
                    "[AP] Initialization failed.\n" + ex
                );
            }
        }

        private void ApplyPatches()
        {
            GameplayPatch.Apply(HarmonyInstance);
            ScorePatch.Apply(HarmonyInstance);
            CityPatch.Apply(HarmonyInstance);
            GameTickPatch.Apply(HarmonyInstance);
            ChallengePatch.Apply(HarmonyInstance);
            ResumePatch.Apply(HarmonyInstance);
            WeeklyProgressionPatch.Apply(HarmonyInstance);
        }

        public override void OnDeinitializeMelon()
        {
            LocalServer.Stop();

            LoggerInstance.Msg(
                "[AP] Integration stopped."
            );
        }
    }
}