using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;

namespace MiniMotorwaysAP.Patches
{
    public static class GameplayPatch
    {
        public static bool IsPlaying = false;

        public static object ActiveScoreModel = null;

        private static object activeScreen;
        private static FieldInfo scoreModelField;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type screenType = GameAssembly.GetTypeByName(
    "Motorways.Views.GameUIScreen"
);

            if (screenType == null)
            {
                MelonLogger.Error(
                    "[AP] GameUIScreen not found."
                );
                return;
            }

            scoreModelField = AccessTools.Field(
                screenType,
                "_scoreModel"
            );

            MethodInfo enter = AccessTools.Method(
                screenType,
                "OnTransitionedIn"
            );

            MethodInfo exit = AccessTools.Method(
                screenType,
                "OnTransitionedOut"
            );

            MethodInfo leaving = AccessTools.Method(
                screenType,
                "TransitionOut"
            );

            if (scoreModelField == null ||
                enter == null ||
                exit == null)
            {
                MelonLogger.Error(
                    "[AP] Gameplay members not found."
                );
                return;
            }

            harmony.Patch(
                enter,
                postfix: new HarmonyMethod(
                    typeof(GameplayPatch),
                    nameof(OnEnter)
                )
            );

            harmony.Patch(
                exit,
                postfix: new HarmonyMethod(
                    typeof(GameplayPatch),
                    nameof(OnExit)
                )
            );

            if (leaving != null)
            {
                harmony.Patch(
                    leaving,
                    prefix: new HarmonyMethod(
                        typeof(GameplayPatch),
                        nameof(OnExit)
                    )
                );
            }

            MelonLogger.Msg(
                "[AP] Gameplay detection patched!"
            );
        }

        public static void OnEnter(object __instance)
        {
            ResumePatch.Reset();
            IsPlaying = false;
            ActiveScoreModel = null;
            activeScreen = __instance;

            try
            {
                ActiveScoreModel =
                    scoreModelField.GetValue(__instance);

                IsPlaying = ActiveScoreModel != null;

                if (IsPlaying)
                {
                    MelonLogger.Msg(
                        "[AP] Gameplay started!"
                    );
                }
                else
                {
                    MelonLogger.Warning(
                        "[AP] No active ScoreModel found."
                    );
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(ex.ToString());
            }
        }

        public static void OnExit(object __instance)
        {
            if (!ReferenceEquals(activeScreen, __instance))
                return;

            IsPlaying = false;
            ActiveScoreModel = null;
            activeScreen = null;

            MelonLogger.Msg(
                "[AP] Gameplay stopped!"
            );
        }
    }
}