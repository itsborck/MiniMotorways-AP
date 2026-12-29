using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using MiniMotorwaysAP.Archipelago;

namespace MiniMotorwaysAP.Patches
{
    internal static class DeathLinkPatch
    {
        private static FieldInfo scoreField;
        private static FieldInfo activeField;

        private static MethodInfo overcrowdedMethod;

        private static string currentRun;
        private static string pendingDeath;
        private static string finishedRun;

        private static DateTime nextHeartbeat;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            try
            {
                Type destinationType =
                    GameAssembly.GetTypeByName(
                        "Motorways.Models.DestinationModel"
                    );

                if (destinationType == null)
                {
                    MelonLogger.Error(
                        "[AP DEATHLINK] DestinationModel not found."
                    );

                    return;
                }

                scoreField = AccessTools.Field(
                    destinationType,
                    "_scoreKeeper"
                );

                activeField = AccessTools.Field(
                    destinationType,
                    "isActive"
                );

                overcrowdedMethod = AccessTools.DeclaredMethod(
                    destinationType,
                    "OnOvercrowded",
                    Type.EmptyTypes
                );

                MethodInfo arrivalMethod =
                    AccessTools.DeclaredMethod(
                        destinationType,
                        "AcceptVehicleArrival"
                    );

                if (scoreField == null ||
                    activeField == null ||
                    activeField.FieldType != typeof(bool) ||
                    overcrowdedMethod == null ||
                    arrivalMethod == null)
                {
                    MelonLogger.Error(
                        "[AP DEATHLINK] Required members missing."
                    );

                    return;
                }

                harmony.Patch(
                    overcrowdedMethod,
                    prefix: new HarmonyMethod(
                        typeof(DeathLinkPatch),
                        nameof(OnOvercrowded)
                    )
                );

                harmony.Patch(
                    arrivalMethod,
                    postfix: new HarmonyMethod(
                        typeof(DeathLinkPatch),
                        nameof(OnVehicleArrival)
                    )
                );

                MelonLogger.Msg(
                    "[AP DEATHLINK] DeathLink patched!"
                );
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP DEATHLINK] Patch failed: " + ex
                );
            }
        }

        private static string GetCurrentRun()
        {
            string id = CityPatch.CurrentInstanceId;

            if (!GameplayPatch.IsPlaying)
                return null;

            if (GameplayPatch.ActiveScoreModel == null)
                return null;

            if (GameState.GetAPMode() != "normal")
                return null;

            if (string.IsNullOrEmpty(id))
                return null;

            if (id == Guid.Empty.ToString())
                return null;

            if (id == finishedRun)
                return null;

            return id;
        }

        public static void Reset()
        {
            if (currentRun != null)
            {
                LocalServer.Send(
                    $"DEATH_END {currentRun}"
                );
            }

            currentRun = null;
            pendingDeath = null;
        }

        public static void Tick()
        {
            string id = GetCurrentRun();

            if (id != currentRun)
            {
                Reset();

                currentRun = id;
                nextHeartbeat = DateTime.MinValue;
            }

            if (currentRun == null)
                return;

            if (DateTime.UtcNow < nextHeartbeat)
                return;

            nextHeartbeat = DateTime.UtcNow.AddSeconds(1);

            LocalServer.Send(
                $"DEATH_RUN {currentRun} {GameState.CurrentCity}"
            );
        }

        public static void RequestDeath(string runId)
        {
            if (runId != currentRun)
                return;

            if (runId != GetCurrentRun())
                return;

            if (pendingDeath != null)
                return;

            pendingDeath = runId;

            MelonLogger.Msg(
                "[AP DEATHLINK] Incoming death queued."
            );
        }

        private static bool IsActiveDestination(
            object destination)
        {
            if (currentRun == null)
                return false;

            if (currentRun != GetCurrentRun())
                return false;

            object scoreModel =
                scoreField.GetValue(destination);

            return ReferenceEquals(
                scoreModel,
                GameplayPatch.ActiveScoreModel
            );
        }

        // Detect a natural game over.
        private static void OnOvercrowded(
            object __instance)
        {
            try
            {
                if (!IsActiveDestination(__instance))
                    return;

                finishedRun = currentRun;

                MelonLogger.Msg(
                    $"[AP DEATHLINK] Natural death detected: " +
                    $"{GameState.CurrentCity}"
                );

                LocalServer.Send(
                    $"DEATH_LOSS {currentRun} " +
                    $"{GameState.CurrentCity}"
                );

                Reset();
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP DEATHLINK] Detection error: " + ex
                );
            }
        }

        // Apply an incoming death through an active destination.
        private static void OnVehicleArrival(
            object __instance)
        {
            if (pendingDeath == null)
                return;

            if (pendingDeath != currentRun)
                return;

            try
            {
                if (!IsActiveDestination(__instance))
                    return;

                if (!(bool)activeField.GetValue(__instance))
                    return;

                string runId = currentRun;

                // Prevent this death from being sent back.
                finishedRun = runId;

                Reset();

                MelonLogger.Msg(
                    "[AP DEATHLINK] Triggering overcrowding..."
                );

                overcrowdedMethod.Invoke(
                    __instance,
                    null
                );

                MelonLogger.Msg(
                    "[AP DEATHLINK] Overcrowding method invoked."
                );
            }
            catch (Exception ex)
            {
                finishedRun = null;
                pendingDeath = null;

                MelonLogger.Error(
                    "[AP DEATHLINK] Failed to apply death: " +
                    ex.GetBaseException().Message
                );
            }
        }
    }
}