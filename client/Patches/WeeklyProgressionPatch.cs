using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using MelonLoader;
using MiniMotorwaysAP.Archipelago;

namespace MiniMotorwaysAP.Patches
{
    public static class WeeklyProgressionPatch
    {
        private static FieldInfo processClockField;
        private static FieldInfo processUpgradesField;
        private static FieldInfo scoreUpgradesField;
        private static FieldInfo pendingChoicesField;

        private static PropertyInfo weekProperty;
        private static PropertyInfo dayProperty;
        private static PropertyInfo expansionWeekProperty;

        private static PropertyInfo totalGrantedProperty;
        private static PropertyInfo totalClaimedProperty;

        private static int lastWeek = -1;
        private static int lastExpansionWeek = -1;
        private static int lastReportedWeek = 0;
        private static int lastBlockedWeek = -1;
        private static int skippedUpgrades = 0;

        [ThreadStatic]
        private static object schedulingDatabase;

        private static object lastDatabase;

        public static void Apply(HarmonyLib.Harmony harmony)
        {
            Type processType = GameAssembly.GetTypeByName(
                "Motorways.Processes.UpgradeAwardingProcess"
            );

            Type clockType = GameAssembly.GetTypeByName(
                "Motorways.Models.ClockModel"
            );

            Type databaseType = GameAssembly.GetTypeByName(
                "Motorways.Models.UpgradeDatabaseModel"
            );

            Type scoreType = GameAssembly.GetTypeByName(
                "Motorways.Models.ScoreModel"
            );

            if (processType == null ||
                clockType == null ||
                databaseType == null ||
                scoreType == null)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] Required classes missing."
                );

                return;
            }

            processClockField = AccessTools.Field(
                processType,
                "_clock"
            );

            processUpgradesField = AccessTools.Field(
                processType,
                "_upgrades"
            );

            scoreUpgradesField = AccessTools.Field(
                scoreType,
                "_upgrades"
            );

            weekProperty = AccessTools.Property(
                clockType,
                "Week"
            );

            dayProperty = AccessTools.Property(
                clockType,
                "Day"
            );

            expansionWeekProperty = AccessTools.Property(
                clockType,
                "ExpansionWeek"
            );

            totalGrantedProperty = AccessTools.Property(
                databaseType,
                "TotalGrantedUpgradesCount"
            );

            totalClaimedProperty = AccessTools.Property(
                databaseType,
                "TotalClaimedPackages"
            );

            pendingChoicesField = AccessTools.Field(
                databaseType,
                "pendingUpgradeChoices"
            );

            MethodInfo step = processType.GetMethod(
                "Step",
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.DeclaredOnly
            );

            MethodInfo grant = AccessTools.Method(
                processType,
                "GrantUpgradeChoice",
                new Type[] { typeof(int) }
            );

            if (step == null ||
                grant == null ||
                processClockField == null ||
                processUpgradesField == null ||
                scoreUpgradesField == null ||
                weekProperty == null ||
                dayProperty == null ||
                expansionWeekProperty == null ||
                totalGrantedProperty == null ||
                totalClaimedProperty == null)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] Required members missing."
                );

                return;
            }

            MethodInfo grantedGetter =
                totalGrantedProperty.GetGetMethod(true);

            if (grantedGetter == null)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] Granted upgrade getter missing."
                );

                return;
            }

            harmony.Patch(
                grantedGetter,
                postfix: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(AdjustGrantedCount)
                )
            );

            harmony.Patch(
                step,
                prefix: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(BeforeStep)
                ),
                postfix: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(OnStep)
                ),
                finalizer: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(AfterStep)
                )
            );

            MelonLogger.Msg(
                "[AP WEEKLY] Upgrade scheduling patched!"
            );

            harmony.Patch(
                grant,
                prefix: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(BeforeGrant)
                ),
                postfix: new HarmonyMethod(
                    typeof(WeeklyProgressionPatch),
                    nameof(AfterGrant)
                )
            );

            MelonLogger.Msg(
                "[AP WEEKLY] Weekly progression patched!"
            );
        }

        private static bool IsActiveGame(
            object process)
        {
            if (!GameplayPatch.IsPlaying ||
                GameplayPatch.ActiveScoreModel == null)
            {
                return false;
            }

            object activeDatabase =
                scoreUpgradesField.GetValue(
                    GameplayPatch.ActiveScoreModel
                );

            object processDatabase =
                processUpgradesField.GetValue(process);

            return activeDatabase != null &&
                ReferenceEquals(
                    activeDatabase,
                    processDatabase
                );
        }

        private static void InspectSavedRun(
            object process,
            object database)
        {
            try
            {
                object clock =
                    processClockField.GetValue(process);

                if (clock == null || database == null)
                    return;

                int week = (int)weekProperty.GetValue(
                    clock,
                    null
                );

                int day = (int)dayProperty.GetValue(
                    clock,
                    null
                );

                int granted = (int)totalGrantedProperty.GetValue(
                    database,
                    null
                );

                int claimed = (int)totalClaimedProperty.GetValue(
                    database,
                    null
                );

                int estimatedSkipped = Math.Max(
                    0,
                    week - granted
                );

                IList pendingChoices =
                    pendingChoicesField?.GetValue(database)
                    as IList;

                int pendingCount =
                    pendingChoices?.Count ?? -1;

                MelonLogger.Msg(
                    $"[AP SAVE] Pending upgrade choices: {pendingCount}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Granted minus claimed: {granted - claimed}"
                );

                MelonLogger.Msg(
                    "[AP SAVE] ===== RUN INSPECTION ====="
                );

                MelonLogger.Msg(
                    $"[AP SAVE] City: {GameState.CurrentCity}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Instance ID: " +
                    CityPatch.CurrentInstanceId
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Week: {week}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Day: {day}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Actual granted: {granted}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Actual claimed: {claimed}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Estimated skipped: " +
                    estimatedSkipped
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Stored skipped: " +
                    skippedUpgrades
                );

                MelonLogger.Msg(
                    "[AP SAVE] =========================="
                );
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP SAVE] Inspection failed: " + ex
                );
            }
        }

        public static void OnStep(object __instance)
        {
            try
            {
                if (!IsActiveGame(__instance))
                    return;

                object clock =
                    processClockField.GetValue(__instance);

                object database =
                    processUpgradesField.GetValue(__instance);

                if (clock == null || database == null)
                    return;

                if (!ReferenceEquals(
                    lastDatabase,
                    database))
                {
                    lastDatabase = database;
                    lastWeek = -1;
                    lastExpansionWeek = -1;
                }

                int week = (int)weekProperty.GetValue(
                    clock,
                    null
                );

                int expansionWeek =
                    (int)expansionWeekProperty.GetValue(
                        clock,
                        null
                    );

                if (week == lastWeek &&
                    expansionWeek == lastExpansionWeek)
                {
                    return;
                }

                lastWeek = week;
                lastExpansionWeek = expansionWeek;

                PrintState(
                    __instance,
                    "WEEK CHANGED"
                );

                if (week > 0 && week > lastReportedWeek && GameState.CurrentMode == "Normal" && ChallengePatch.ChallengeType == "None")
                {
                    lastReportedWeek = week;

                    string city = GameState.CurrentCity;

                    MelonLogger.Msg($"[AP CHECK] {city} | Normal | " +
                                    $"Completed Week {week}");

                    LocalServer.Send($"WEEK {city} normal {week}");
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] " + ex.Message
                );
            }
        }

        public static void BeforeStep(object __instance)
        {
            schedulingDatabase = null;

            try
            {
                if (!IsActiveGame(__instance))
                    return;

                if (GameState.CurrentMode != "Normal")
                    return;

                if (ChallengePatch.ChallengeType != "None")
                    return;

                object database =
                    processUpgradesField.GetValue(__instance);

                if (database == null)
                    return;

                if (!ReferenceEquals(lastDatabase, database))
                {
                    lastDatabase = database;

                    lastWeek = -1;
                    lastExpansionWeek = -1;
                    lastBlockedWeek = -1;
                    lastReportedWeek = 0;

                    skippedUpgrades = 0;

                    InspectSavedRun(
                        __instance,
                        database
                    );

                    RestoreSavedRun(
                        __instance,
                        database
                    );
                }

                schedulingDatabase = database;
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] BeforeStep error: " +
                    ex.Message
                );
            }
        }

        public static void AdjustGrantedCount(
            object __instance,
            ref int __result)
        {
            if (schedulingDatabase == null)
                return;

            if (!ReferenceEquals(
                schedulingDatabase,
                __instance))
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

        public static bool BeforeGrant(
            object __instance,
            int __0)
        {
            try
            {
                if (!IsActiveGame(__instance))
                {
                    object loadingClock =
                        processClockField.GetValue(__instance);

                    if (loadingClock != null)
                    {
                        int loadingWeek =
                            (int)weekProperty.GetValue(
                                loadingClock,
                                null
                            );

                        MelonLogger.Msg(
                            $"[AP SAVE] Upgrade outside active gameplay | " +
                            $"Week: {loadingWeek} | " +
                            $"Required: {__0}"
                        );
                    }

                    return true;
                }

                if (GameState.CurrentMode != "Normal")
                    return true;

                if (ChallengePatch.ChallengeType != "None")
                    return true;

                if (schedulingDatabase == null)
                    return true;

                object clock =
                    processClockField.GetValue(__instance);

                if (clock == null)
                    return true;

                int week = (int)weekProperty.GetValue(
                    clock,
                    null
                );

                if (week < 1)
                    return true;

                string city = GameState.CurrentCity;
                string mode = "normal";

                int unlocked =
                    WeeklyRewardManager.GetRewards(
                        city,
                        mode
                    );

                bool allowed =
                    WeeklyRewardManager.CanReceiveReward(
                        city,
                        mode,
                        week
                    );

                if (allowed)
                {
                    MelonLogger.Msg(
                        $"[AP WEEKLY] ALLOWED | {city} | " +
                        $"Week {week} | Unlocked: {unlocked}"
                    );

                    return true;
                }

                // Diagnostic fallback if the scheduler
                // does not respect our adjusted count.
                if (lastBlockedWeek == week)
                {
                    MelonLogger.Warning(
                        $"[AP WEEKLY] SCHEDULER RETRY | " +
                        $"{city} | Week {week}"
                    );

                    // Undo this week's virtual grant
                    // because a real grant will occur.
                    skippedUpgrades = Math.Max(
                        0,
                        skippedUpgrades - 1
                    );

                    lastBlockedWeek = -1;

                    RunStateManager.Save(
                        CityPatch.CurrentInstanceId,
                        city,
                        week,
                        skippedUpgrades,
                        (int)totalClaimedProperty.GetValue(
                            schedulingDatabase, null
                        )
                    );

                    return true;
                }

                lastBlockedWeek = week;

                skippedUpgrades++;

                int actualClaimed =
                    (int)totalClaimedProperty.GetValue(
                        schedulingDatabase, null
                    );

                RunStateManager.Save(
                    CityPatch.CurrentInstanceId,
                    city,
                    week,
                    skippedUpgrades,
                    actualClaimed
                );

                MelonLogger.Msg(
                    $"[AP WEEKLY] BLOCKED | {city} | " +
                    $"Week {week} | " +
                    $"Unlocked: {unlocked} | " +
                    $"Skipped: {skippedUpgrades}"
                );

                return false;
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] Reward restriction error: " +
                    ex
                );

                return true;
            }
        }

        public static void AfterGrant(
            object __instance)
        {
            try
            {
                if (!IsActiveGame(__instance))
                    return;

                PrintState(
                    __instance,
                    "AFTER REWARD ATTEMPT"
                );
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP WEEKLY] " + ex.Message
                );
            }
        }

        private static void PrintState(
            object process,
            string eventName)
        {
            object clock =
                processClockField.GetValue(process);

            object database =
                processUpgradesField.GetValue(process);

            if (clock == null || database == null)
                return;

            int week = (int)weekProperty.GetValue(
                clock,
                null
            );

            int day = (int)dayProperty.GetValue(
                clock,
                null
            );

            int expansionWeek =
                (int)expansionWeekProperty.GetValue(
                    clock,
                    null
                );

            int granted =
                (int)totalGrantedProperty.GetValue(
                    database,
                    null
                );

            int claimed =
                (int)totalClaimedProperty.GetValue(
                    database,
                    null
                );

            MelonLogger.Msg(
                $"[AP WEEKLY] {eventName}" +
                $" | City: {GameState.CurrentCity}" +
                $" | Mode: {GameState.CurrentMode}" +
                $" | Week: {week}" +
                $" | Day: {day}" +
                $" | ExpansionWeek: {expansionWeek}" +
                $" | Granted: {granted}" +
                $" | Claimed: {claimed}"
            );
        }

        private static void RestoreSavedRun(
            object process,
            object database)
        {
            try
            {
                if (GameState.CurrentMode != "Normal")
                    return;

                if (ChallengePatch.ChallengeType != "None")
                    return;

                if (pendingChoicesField == null)
                    return;

                if (string.IsNullOrEmpty(
                    WeeklyRewardManager.SessionId))
                {
                    return;
                }

                object clock =
                    processClockField.GetValue(process);

                if (clock == null)
                    return;

                int week = (int)weekProperty.GetValue(
                    clock,
                    null
                );

                if (week < 1)
                    return;

                int savedWeek;
                int savedSkipped;
                int savedClaimed;

                bool found = RunStateManager.TryLoad(
                    CityPatch.CurrentInstanceId,
                    GameState.CurrentCity,
                    out savedWeek,
                    out savedSkipped,
                    out savedClaimed
                );

                if (!found)
                {
                    MelonLogger.Msg(
                        "[AP SAVE] No matching run state."
                    );

                    return;
                }

                if (savedSkipped == 0)
                    return;

                int granted =
                    (int)totalGrantedProperty.GetValue(
                        database,
                        null
                    );

                int claimed =
                    (int)totalClaimedProperty.GetValue(
                        database,
                        null
                    );

                IList pending =
                    pendingChoicesField.GetValue(
                        database
                    ) as IList;

                if (pending == null ||
                    pending.IsReadOnly ||
                    pending.IsFixedSize)
                {
                    return;
                }

                MelonLogger.Msg(
                    "[AP SAVE] Matching run found."
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Saved week: {savedWeek}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Saved skipped: {savedSkipped}"
                );

                MelonLogger.Msg(
                    $"[AP SAVE] Pending choices: {pending.Count}"
                );

                // Only restore an exact matching snapshot.

                if (week != savedWeek ||
                    claimed != savedClaimed ||
                    savedClaimed + savedSkipped != savedWeek)
                {
                    MelonLogger.Warning(
                        "[AP SAVE] Run state mismatch. " +
                        "Leaving upgrade choices unchanged."
                    );

                    return;
                }

                // Handle returning to an existing simulation
                // where the pending choices were not recreated.

                if (pending.Count == 0 &&
                    granted == claimed)
                {
                    skippedUpgrades = savedSkipped;

                    MelonLogger.Msg(
                        "[AP SAVE] Restored skipped counter."
                    );

                    return;
                }

                // Only remove choices when every pending
                // choice matches a recorded skipped upgrade.

                if (pending.Count != savedSkipped ||
                    granted - claimed != savedSkipped ||
                    granted != week)
                {
                    MelonLogger.Warning(
                        "[AP SAVE] Unexpected upgrade count. " +
                        "Leaving choices unchanged."
                    );

                    return;
                }

                ArrayList backup = new ArrayList(pending);

                try
                {
                    pending.Clear();

                    int actualGranted =
                        (int)totalGrantedProperty.GetValue(
                            database,
                            null
                        );

                    if (actualGranted != claimed)
                    {
                        throw new InvalidOperationException(
                            "Unexpected granted count after removal."
                        );
                    }

                    skippedUpgrades = savedSkipped;

                    MelonLogger.Msg(
                        "[AP SAVE] Restoration successful!"
                    );

                    MelonLogger.Msg(
                        $"[AP SAVE] Removed " +
                        $"{savedSkipped} reconstructed upgrades."
                    );

                    MelonLogger.Msg(
                        $"[AP SAVE] Restored skipped count: " +
                        $"{skippedUpgrades}"
                    );
                }
                catch
                {
                    pending.Clear();

                    foreach (object choice in backup)
                    {
                        pending.Add(choice);
                    }

                    throw;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP SAVE] Restoration failed: " +
                    ex
                );
            }
        }

        public static void Reset()
        {
            lastWeek = -1;
            lastExpansionWeek = -1;

            lastReportedWeek = 0;
            lastBlockedWeek = -1;

            skippedUpgrades = 0;
            schedulingDatabase = null;

            lastDatabase = null;
        }
    }
}