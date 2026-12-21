using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;

namespace MiniMotorwaysAP.Patches
{
    public static class ScorePatch
    {
        private static PropertyInfo scoreProperty;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type scoreType = GameAssembly.GetTypeByName(
    "Motorways.Models.ScoreModel"
);

            if (scoreType == null)
            {
                MelonLogger.Error("ScoreModel not found.");
                return;
            }

            scoreProperty = AccessTools.Property(
                scoreType,
                "Score"
            );

            MethodInfo addScore = AccessTools.Method(
                scoreType,
                "AddScore",
                Type.EmptyTypes
            );

            MethodInfo reset = AccessTools.Method(
                scoreType,
                "Reset",
                Type.EmptyTypes
            );

            if (scoreProperty == null || addScore == null)
            {
                MelonLogger.Error(
                    "Score property or AddScore not found."
                );

                return;
            }

            harmony.Patch(
                addScore,
                postfix: new HarmonyMethod(
                    typeof(ScorePatch),
                    nameof(OnScoreAdded)
                )
            );

            MelonLogger.Msg("[AP] AddScore patched!");

            if (reset != null)
            {
                harmony.Patch(
                    reset,
                    postfix: new HarmonyMethod(
                        typeof(ScorePatch),
                        nameof(OnScoreReset)
                    )
                );

                MelonLogger.Msg("[AP] Score reset patched!");
            }
        }

        public static void OnScoreAdded(object __instance)
        {
            // Ignore background simulations
            if (!GameplayPatch.IsPlaying)
                return;

            // Only track the player's active game
            if (!ReferenceEquals(
                __instance,
                GameplayPatch.ActiveScoreModel))
                return;

            try
            {
                int score = (int)scoreProperty.GetValue(
                    __instance,
                    null
                );

                GameState.UpdateScore(score);
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP] Score error: " + ex.Message
                );
            }
        }

        public static void OnScoreReset(object __instance)
        {
            if (!GameplayPatch.IsPlaying)
                return;

            if (!ReferenceEquals(
                __instance,
                GameplayPatch.ActiveScoreModel))
                return;

            GameState.ResetScore();
        }
    }
}