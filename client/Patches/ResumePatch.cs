using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;

namespace MiniMotorwaysAP.Patches
{
    public static class ResumePatch
    {
        private static FieldInfo cityModelField;
        private static FieldInfo processCityField;
        private static FieldInfo scoreCityField;

        private static FieldInfo cityNameField;
        private static FieldInfo challengesField;
        private static FieldInfo challengeTypeField;
        private static FieldInfo challengeIndexField;

        private static PropertyInfo modeProperty;
        private static PropertyInfo instanceIdProperty;
        private static PropertyInfo scoreProperty;

        private static object lastScoreModel;

        private static bool errorLogged;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type processType =
                GameAssembly.GetTypeByName(
                    "Motorways.Processes.AchievementCheckingProcess"
                );

            Type cityType =
                GameAssembly.GetTypeByName(
                    "Motorways.Models.CityModel"
                );

            Type scoreType =
                GameAssembly.GetTypeByName(
                    "Motorways.Models.ScoreModel"
                );

            Type challengeType =
                GameAssembly.GetTypeByName(
                    "Motorways.Models.ActiveChallengesModel"
                );

            if (processType == null ||
                cityType == null ||
                scoreType == null ||
                challengeType == null)
            {
                MelonLogger.Error(
                    "[AP SAVE] Resume classes missing."
                );

                return;
            }

            cityModelField = AccessTools.Field(
                processType,
                "_cityModel"
            );

            processCityField = AccessTools.Field(
                processType,
                "_city"
            );

            scoreCityField = AccessTools.Field(
                scoreType,
                "_city"
            );

            cityNameField = AccessTools.Field(
                cityType,
                "cityName"
            );

            modeProperty = AccessTools.Property(
                cityType,
                "Mode"
            );

            instanceIdProperty = AccessTools.Property(
                cityType,
                "InstanceId"
            );

            scoreProperty = AccessTools.Property(
                scoreType,
                "Score"
            );

            challengesField = AccessTools.Field(
                processType,
                "_challenges"
            );

            challengeTypeField = AccessTools.Field(
                challengeType,
                "challengeType"
            );

            challengeIndexField = AccessTools.Field(
                challengeType,
                "cityChallengeIndex"
            );

            MethodInfo step = processType.GetMethod(
                "Step",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly
            );

            if (step == null ||
                cityModelField == null ||
                processCityField == null ||
                scoreCityField == null ||
                cityNameField == null ||
                modeProperty == null ||
                instanceIdProperty == null ||
                challengesField == null ||
                challengeTypeField == null ||
                challengeIndexField == null)
            {
                MelonLogger.Error(
                    "[AP SAVE] Resume members missing."
                );

                return;
            }

            harmony.Patch(
                step,
                prefix: new HarmonyMethod(
                    typeof(ResumePatch),
                    nameof(OnStep)
                )
            );

            MelonLogger.Msg(
                "[AP SAVE] Resume detection patched!"
            );
        }

        public static void OnStep(object __instance)
        {
            try
            {
                if (!GameplayPatch.IsPlaying)
                    return;

                object scoreModel =
                    GameplayPatch.ActiveScoreModel;

                if (scoreModel == null)
                    return;

                // Only inspect once per active simulation.
                if (ReferenceEquals(
                    lastScoreModel,
                    scoreModel))
                {
                    return;
                }

                object processCity =
                    processCityField.GetValue(__instance);

                object activeCity =
                    scoreCityField.GetValue(scoreModel);

                // Ignore background simulations.
                if (activeCity == null ||
                    !ReferenceEquals(
                        processCity,
                        activeCity))
                {
                    return;
                }

                object cityModel =
                    cityModelField.GetValue(__instance);

                if (cityModel == null)
                    return;

                string city =
                    cityNameField.GetValue(
                        cityModel
                    ) as string;

                string mode =
                    modeProperty.GetValue(
                        cityModel,
                        null
                    )?.ToString();

                string instanceId =
                    instanceIdProperty.GetValue(
                        cityModel,
                        null
                    )?.ToString();

                if (string.IsNullOrEmpty(city) ||
                    string.IsNullOrEmpty(mode) ||
                    city == "Unknown" ||
                    city == "None" ||
                    mode == "Background")
                {
                    return;
                }

                object challenges =
                    challengesField.GetValue(__instance);

                if (challenges == null)
                    return;

                string challengeType =
                    challengeTypeField.GetValue(
                        challenges
                    )?.ToString() ?? "Unknown";

                int challengeIndex =
                    (int)challengeIndexField.GetValue(
                        challenges
                    );

                int score = 0;

                if (scoreProperty != null)
                {
                    score = (int)scoreProperty.GetValue(
                        scoreModel,
                        null
                    );
                }

                bool needsRecovery =
                    GameState.CurrentCity != city ||
                    GameState.CurrentMode != mode ||
                    CityPatch.CurrentInstanceId != instanceId;

                lastScoreModel = scoreModel;

                ChallengePatch.ChallengeType =
                    challengeType;

                ChallengePatch.ChallengeIndex =
                    challengeIndex;

                if (!needsRecovery)
                    return;

                GameState.CurrentCity = city;
                GameState.CurrentMode = mode;
                GameState.CurrentScore = score;

                CityPatch.CurrentInstanceId =
                    instanceId ?? "";

                WeeklyProgressionPatch.Reset();

                MelonLogger.Msg(
                    "[AP SAVE] ===== RUN RECOVERED ====="
                );

                MelonLogger.Msg(
                    $"[AP SAVE] City: {city}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Mode: {mode}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Score: {score}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Instance ID: {instanceId}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Challenge: {challengeType}"
                );

                MelonLogger.Msg(
                    "[AP SAVE] ========================="
                );
            }
            catch (Exception ex)
            {
                if (!errorLogged)
                {
                    errorLogged = true;

                    MelonLogger.Error(
                        "[AP SAVE] Resume detection error: " +
                        ex
                    );
                }
            }
        }

        public static void Reset()
        {
            lastScoreModel = null;
            errorLogged = false;
        }
    }
}