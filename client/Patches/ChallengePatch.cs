using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;

namespace MiniMotorwaysAP.Patches
{
    public static class ChallengePatch
    {
        private static FieldInfo challengeTypeField;
        private static FieldInfo challengeIndexField;

        public static string ChallengeType = "None";

        public static int ChallengeIndex = -1;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type gameType = GameAssembly.GetTypeByName(
                "Motorways.MotorwaysGame"
            );

            Type cityType = GameAssembly.GetTypeByName(
                "Motorways.CityDefinition"
            );

            Type modeType = GameAssembly.GetTypeByName(
                "Motorways.GameMode"
            );

            Type challengeType = GameAssembly.GetTypeByName(
                "Motorways.MapChallenge"
            );

            if (gameType == null ||
                cityType == null ||
                modeType == null ||
                challengeType == null)
            {
                MelonLogger.Error(
                    "[AP MODE] Required classes missing."
                );

                return;
            }

            challengeTypeField = AccessTools.Field(
                challengeType,
                "type"
            );

            challengeIndexField = AccessTools.Field(
                challengeType,
                "cityChallengeIndex"
            );

            MethodInfo start = AccessTools.Method(
                gameType,
                "Start",
                new Type[]
                {
                    cityType,
                    modeType,
                    challengeType,
                    typeof(bool)
                }
            );

            if (start == null ||
                challengeTypeField == null ||
                challengeIndexField == null)
            {
                MelonLogger.Error(
                    "[AP MODE] Challenge members missing."
                );

                return;
            }

            harmony.Patch(
                start,
                prefix: new HarmonyMethod(
                    typeof(ChallengePatch),
                    nameof(OnGameStart)
                )
            );

            MelonLogger.Msg(
                "[AP MODE] Challenge detection patched!"
            );
        }

        public static void OnGameStart(
            object __1,
            object __2)
        {
            try
            {
                string mode = __1.ToString();

                if (mode == "Background")
                    return;

                ChallengeType = "None";
                ChallengeIndex = -1;

                if (__2 != null)
                {
                    ChallengeType =
                        challengeTypeField
                            .GetValue(__2)
                            .ToString();

                    ChallengeIndex =
                        (int)challengeIndexField
                            .GetValue(__2);
                }

                WeeklyProgressionPatch.Reset();

                MelonLogger.Msg(
                    "[AP MODE] ========================"
                );

                MelonLogger.Msg(
                    $"[AP MODE] Game mode: {mode}"
                );

                MelonLogger.Msg(
                    $"[AP MODE] Challenge type: {ChallengeType}"
                );

                MelonLogger.Msg(
                    $"[AP MODE] Challenge index: {ChallengeIndex}"
                );

                MelonLogger.Msg(
                    "[AP MODE] ========================"
                );
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP MODE] " + ex.ToString()
                );
            }
        }
    }
}