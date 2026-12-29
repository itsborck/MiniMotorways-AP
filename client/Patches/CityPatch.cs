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

        private static PropertyInfo instanceIdProperty;

        public static string CurrentInstanceId = "";

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type cityType = GameAssembly.GetTypeByName("Motorways.Models.CityModel");

            if (cityType == null)
            {
                MelonLogger.Error("[AP] CityModel not found.");
                return;
            }
            cityNameField = AccessTools.Field(cityType, "cityName");
            modeProperty = AccessTools.Property(cityType, "Mode");
            instanceIdProperty = AccessTools.Property(cityType, "InstanceId");
            MethodInfo startGame = AccessTools.Method(cityType, "StartGameInMode");

            if (startGame == null || cityNameField == null || modeProperty == null)
            {
                MelonLogger.Error("[AP] City tracking members missing.");
                return;
            }

            harmony.Patch(startGame, postfix: new HarmonyMethod(typeof(CityPatch), nameof(OnGameStarted)));
            APLog.Debug("[AP] City detection patched.");
        }

        public static void OnGameStarted(object __instance)
        {
            try
            {
                string city = cityNameField.GetValue(__instance) as string;
                string mode = modeProperty.GetValue(__instance, null)?.ToString() ?? "Unknown";

                if (mode == "Background")
                    return;

                if (string.IsNullOrEmpty(city) || city == "None" || city == "Unknown")
                {
                    return;
                }
                CurrentInstanceId = instanceIdProperty?.GetValue(__instance, null)?.ToString() ?? "";
                APLog.Debug("[AP SAVE] ========================");
                APLog.Debug($"[AP SAVE] City: {city}");
                APLog.Debug($"[AP SAVE] Mode: {mode}");
                APLog.Debug($"[AP SAVE] Instance ID: {CurrentInstanceId}");
                APLog.Debug("[AP SAVE] ========================");

                GameState.StartRun(city, mode);
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP SAVE] City detection error: " + ex);
            }
        }
    }
}