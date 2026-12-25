using System;
using System.Collections;
using MelonLoader;
using MiniMotorwaysAP.Archipelago;

namespace MiniMotorwaysAP.Patches
{
    public static partial class WeeklyProgressionPatch
    {
        private static void RestoreSavedRun(object process, object database)
        {
            try
            {
                if (!IsNormalRun())
                    return;

                if (pendingChoicesField == null)
                    return;

                if (string.IsNullOrEmpty(WeeklyRewardManager.SessionId))
                {
                    return;
                }
                object clock = processClockField.GetValue(process);

                if (clock == null)
                    return;
                int week = (int)weekProperty.GetValue(clock, null);

                if (week < 1)
                    return;

                int savedWeek;
                int savedSkipped;
                int savedClaimed;
                bool found = RunStateManager.TryLoad(CityPatch.CurrentInstanceId, GameState.CurrentCity,
                                                     out savedWeek, out savedSkipped, out savedClaimed);

                if (!found)
                {
                    MelonLogger.Msg("[AP SAVE] No matching run state.");
                    return;
                }

                if (savedSkipped == 0)
                    return;
                int granted = (int)totalGrantedProperty.GetValue(database, null);
                int claimed = (int)totalClaimedProperty.GetValue(database, null);
                IList pending = pendingChoicesField.GetValue(database) as IList;

                if (pending == null || pending.IsReadOnly || pending.IsFixedSize)
                {
                    return;
                }
                MelonLogger.Msg("[AP SAVE] Matching run found.");
                MelonLogger.Msg($"[AP SAVE] Saved week: {savedWeek}");
                MelonLogger.Msg($"[AP SAVE] Saved skipped: {savedSkipped}");
                MelonLogger.Msg($"[AP SAVE] Pending choices: {pending.Count}");

                // Only restore an exact matching snapshot.

                if (week != savedWeek || claimed != savedClaimed ||
                    savedClaimed + savedSkipped != savedWeek)
                {
                    MelonLogger.Warning("[AP SAVE] Run state mismatch. " +
                                        "Leaving upgrade choices unchanged.");
                    return;
                }

                // Handle returning to an existing simulation
                // where the pending choices were not recreated.

                if (pending.Count == 0 && granted == claimed)
                {
                    skippedUpgrades = savedSkipped;
                    MelonLogger.Msg("[AP SAVE] Restored skipped counter.");
                    return;
                }

                // Only remove choices when every pending
                // choice matches a recorded skipped upgrade.

                if (pending.Count != savedSkipped || granted - claimed != savedSkipped ||
                    granted != week)
                {
                    MelonLogger.Warning("[AP SAVE] Unexpected upgrade count. " +
                                        "Leaving choices unchanged.");
                    return;
                }
                ArrayList backup = new ArrayList(pending);

                try
                {
                    pending.Clear();
                    int actualGranted = (int)totalGrantedProperty.GetValue(database, null);

                    if (actualGranted != claimed)
                    {
                        throw new InvalidOperationException("Unexpected granted count after removal.");
                    }
                    skippedUpgrades = savedSkipped;
                    MelonLogger.Msg("[AP SAVE] Restoration successful!");
                    MelonLogger.Msg($"[AP SAVE] Removed " + $"{savedSkipped} reconstructed upgrades.");
                    MelonLogger.Msg($"[AP SAVE] Restored skipped count: " + $"{skippedUpgrades}");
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
                MelonLogger.Error("[AP SAVE] Restoration failed: " + ex);
            }
        }
    }
}
