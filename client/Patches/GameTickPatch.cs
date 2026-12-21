using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;
using MiniMotorwaysAP.Archipelago;

namespace MiniMotorwaysAP.Patches
{
    public static class GameTickPatch
    {
        private static bool tickConfirmed = false;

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

            MethodInfo tickMethod = null;

            BindingFlags flags =
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly;

            foreach (MethodInfo method in
                screenType.GetMethods(flags))
            {
                if (method.Name != "Tick")
                    continue;

                ParameterInfo[] parameters =
                    method.GetParameters();

                MelonLogger.Msg(
                    $"[AP DEBUG] Found Tick: {method}"
                );

                if (parameters.Length == 2 &&
                    parameters[0].ParameterType.Name
                        == "TimeInterval" &&
                    parameters[1].ParameterType
                        == typeof(float) &&
                    method.ReturnType.Name == "TickResult")
                {
                    if (tickMethod != null)
                    {
                        MelonLogger.Error(
                            "[AP] Multiple matching Tick methods."
                        );

                        return;
                    }

                    tickMethod = method;
                }
            }

            if (tickMethod == null)
            {
                MelonLogger.Error(
                    "[AP] Correct Tick method not found."
                );

                return;
            }

            MelonLogger.Msg(
                $"[AP] Patching: {tickMethod}"
            );

            harmony.Patch(
                tickMethod,
                postfix: new HarmonyMethod(
                    typeof(GameTickPatch),
                    nameof(OnGameTick)
                )
            );

            MelonLogger.Msg(
                "[AP] GameUIScreen.Tick patched!"
            );
        }

        public static void OnGameTick(object __instance)
        {
            if (!tickConfirmed)
            {
                MelonLogger.Msg(
                    "[AP DEBUG] GameUIScreen.Tick is running!"
                );

                tickConfirmed = true;
            }

            if (!GameplayPatch.IsPlaying)
                return;

            try
            {
                LocalServer.Update();
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP] Game tick error: " +
                    ex.ToString()
                );
            }
        }
    }
}