using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;

namespace MiniMotorwaysAP.Patches
{
    public static class CityPatch
    {
        private static FieldInfo cityNameField;
        private static PropertyInfo modeProperty;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type cityType = GameAssembly.GetTypeByName(
    "Motorways.Models.CityModel"
);

            if (cityType == null)
            {
                MelonLogger.Error("CityModel not found.");
                return;
            }

            cityNameField = AccessTools.Field(
                cityType,
                "cityName"
            );

            modeProperty = AccessTools.Property(
                cityType,
                "Mode"
            );

            MethodInfo startGame = AccessTools.Method(
                cityType,
                "StartGameInMode"
            );

            if (startGame == null || cityNameField == null)
            {
                MelonLogger.Error(
                    "City tracking members not found."
                );

                return;
            }

            harmony.Patch(
                startGame,
                postfix: new HarmonyMethod(
                    typeof(CityPatch),
                    nameof(OnGameStarted)
                )
            );

            MelonLogger.Msg("[AP] City detection patched!");
        }

        public static void OnGameStarted(object __instance)
{
    try
    {
        string city = cityNameField.GetValue(
            __instance
        ) as string;

        object modeValue = modeProperty?.GetValue(
            __instance,
            null
        );

        string mode = modeValue?.ToString()
            ?? "Unknown";

        // Ignore background simulations
        if (mode == "Background")
        {
            MelonLogger.Msg(
                "[AP] Ignoring background simulation."
            );

            return;
        }

        // Ignore invalid cities
        if (string.IsNullOrEmpty(city) ||
            city == "None" ||
            city == "Unknown")
        {
            return;
        }

        GameState.StartRun(city, mode);
    }
    catch (Exception ex)
    {
        MelonLogger.Error(
            "[AP] City detection error: " + ex.Message
        );
    }
}
    }
}