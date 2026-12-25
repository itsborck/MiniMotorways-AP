using System;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using MiniMotorwaysAP.Archipelago;

namespace MiniMotorwaysAP.Patches
{
    public static partial class WeeklyProgressionPatch
    {
        private static FieldInfo processClockField;
        private static FieldInfo processUpgradesField;
        private static FieldInfo scoreUpgradesField;
        private static FieldInfo pendingChoicesField;

        private static PropertyInfo weekProperty;

        private static PropertyInfo totalGrantedProperty;
        private static PropertyInfo totalClaimedProperty;

        private static int lastReportedWeek = 0;
        private static int lastBlockedWeek = -1;
        private static int skippedUpgrades = 0;

        [ThreadStatic]
        private static object schedulingDatabase;

        private static object lastDatabase;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type processType = GameAssembly.GetTypeByName("Motorways.Processes.UpgradeAwardingProcess");
            Type clockType = GameAssembly.GetTypeByName("Motorways.Models.ClockModel");
            Type databaseType = GameAssembly.GetTypeByName("Motorways.Models.UpgradeDatabaseModel");
            Type scoreType = GameAssembly.GetTypeByName("Motorways.Models.ScoreModel");

            if (processType == null || clockType == null || databaseType == null || scoreType == null)
            {
                MelonLogger.Error("[AP WEEKLY] Required classes missing.");
                return;
            }
            processClockField = AccessTools.Field(processType, "_clock");
            processUpgradesField = AccessTools.Field(processType, "_upgrades");
            scoreUpgradesField = AccessTools.Field(scoreType, "_upgrades");
            weekProperty = AccessTools.Property(clockType, "Week");
            totalGrantedProperty = AccessTools.Property(databaseType, "TotalGrantedUpgradesCount");
            totalClaimedProperty = AccessTools.Property(databaseType, "TotalClaimedPackages");
            pendingChoicesField = AccessTools.Field(databaseType, "pendingUpgradeChoices");

            MethodInfo step =
                processType.GetMethod("Step", BindingFlags.Instance | BindingFlags.Public |
                                                  BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            MethodInfo grant =
                AccessTools.Method(processType, "GrantUpgradeChoice", new Type[] { typeof(int) });

            if (step == null || grant == null || processClockField == null ||
                processUpgradesField == null || scoreUpgradesField == null || weekProperty == null ||
                totalGrantedProperty == null || totalClaimedProperty == null)
            {
                MelonLogger.Error("[AP WEEKLY] Required members missing.");
                return;
            }
            MethodInfo grantedGetter = totalGrantedProperty.GetGetMethod(true);

            if (grantedGetter == null)
            {
                MelonLogger.Error("[AP WEEKLY] Granted upgrade getter missing.");
                return;
            }

            harmony.Patch(grantedGetter, postfix: new HarmonyMethod(typeof(WeeklyProgressionPatch),
                                                                    nameof(AdjustGrantedCount)));

            harmony.Patch(
                step, prefix: new HarmonyMethod(typeof(WeeklyProgressionPatch), nameof(BeforeStep)),
                postfix: new HarmonyMethod(typeof(WeeklyProgressionPatch), nameof(OnStep)),
                finalizer: new HarmonyMethod(typeof(WeeklyProgressionPatch), nameof(AfterStep)));
            MelonLogger.Msg("[AP WEEKLY] Upgrade scheduling patched!");

            harmony.Patch(
                grant, prefix: new HarmonyMethod(typeof(WeeklyProgressionPatch), nameof(BeforeGrant)));
            MelonLogger.Msg("[AP WEEKLY] Weekly progression patched!");
        }

        private static bool IsNormalRun()
        {
            return GameState.CurrentMode == "Normal" && ChallengePatch.ChallengeType == "None";
        }

        private static bool IsActiveGame(object process)
        {
            if (!GameplayPatch.IsPlaying || GameplayPatch.ActiveScoreModel == null)
            {
                return false;
            }
            object activeDatabase = scoreUpgradesField.GetValue(GameplayPatch.ActiveScoreModel);
            object processDatabase = processUpgradesField.GetValue(process);
            return activeDatabase != null && ReferenceEquals(activeDatabase, processDatabase);
        }

        public static void OnStep(object __instance)
        {
            try
            {
                if (!IsActiveGame(__instance))
                    return;
                object clock = processClockField.GetValue(__instance);

                if (clock == null)
                    return;
                int week = (int)weekProperty.GetValue(clock, null);
                if (week > lastReportedWeek && IsNormalRun())
                {
                    lastReportedWeek = week;
                    string city = GameState.CurrentCity;
                    MelonLogger.Msg($"[AP CHECK] {city} | Normal | " + $"Completed Week {week}");

                    LocalServer.Send($"WEEK {city} normal {week}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP WEEKLY] " + ex.Message);
            }
        }

        public static void BeforeStep(object __instance)
        {
            schedulingDatabase = null;

            try
            {
                if (!IsActiveGame(__instance))
                    return;

                if (!IsNormalRun())
                    return;
                object database = processUpgradesField.GetValue(__instance);

                if (database == null)
                    return;

                if (!ReferenceEquals(lastDatabase, database))
                {
                    Reset();
                    lastDatabase = database;

                    RestoreSavedRun(__instance, database);
                }
                schedulingDatabase = database;
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP WEEKLY] BeforeStep error: " + ex.Message);
            }
        }

        public static void AdjustGrantedCount(object __instance, ref int __result)
        {
            if (schedulingDatabase == null)
                return;

            if (!ReferenceEquals(schedulingDatabase, __instance))
            {
                return;
            }

            if (skippedUpgrades <= 0)
                return;

            __result += skippedUpgrades;
        }

        public static void AfterStep()
        {
            schedulingDatabase = null;
        }

        public static bool BeforeGrant(object __instance)
        {
            try
            {
                if (!IsActiveGame(__instance))
                    return true;

                if (!IsNormalRun())
                    return true;

                if (schedulingDatabase == null)
                    return true;
                object clock = processClockField.GetValue(__instance);

                if (clock == null)
                    return true;
                int week = (int)weekProperty.GetValue(clock, null);

                if (week < 1)
                    return true;
                string city = GameState.CurrentCity;
                string mode = "normal";
                int unlocked = WeeklyRewardManager.GetRewards(city, mode);
                bool allowed = WeeklyRewardManager.CanReceiveReward(city, mode, week);

                if (allowed)
                {
                    MelonLogger.Msg($"[AP WEEKLY] ALLOWED | {city} | " +
                                    $"Week {week} | Unlocked: {unlocked}");
                    return true;
                }

                // Diagnostic fallback if the scheduler
                // does not respect our adjusted count.
                if (lastBlockedWeek == week)
                {
                    MelonLogger.Warning($"[AP WEEKLY] SCHEDULER RETRY | " + $"{city} | Week {week}");

                    // Undo this week's virtual grant
                    // because a real grant will occur.
                    skippedUpgrades = Math.Max(0, skippedUpgrades - 1);
                    lastBlockedWeek = -1;

                    RunStateManager.Save(CityPatch.CurrentInstanceId, city, week, skippedUpgrades,
                                         (int)totalClaimedProperty.GetValue(schedulingDatabase, null));
                    return true;
                }
                lastBlockedWeek = week;

                skippedUpgrades++;
                int actualClaimed = (int)totalClaimedProperty.GetValue(schedulingDatabase, null);

                RunStateManager.Save(CityPatch.CurrentInstanceId, city, week, skippedUpgrades,
                                     actualClaimed);
                MelonLogger.Msg($"[AP WEEKLY] BLOCKED | {city} | " + $"Week {week} | " +
                                $"Unlocked: {unlocked} | " + $"Skipped: {skippedUpgrades}");
                return false;
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[AP WEEKLY] Reward restriction error: " + ex);
                return true;
            }
        }

        public static void Reset()
        {
            lastReportedWeek = 0;
            lastBlockedWeek = -1;
            skippedUpgrades = 0;
            schedulingDatabase = null;
            lastDatabase = null;
        }
    }
}