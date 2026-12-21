using System;
using System.IO;
using MelonLoader;

namespace MiniMotorwaysAP.Archipelago
{
    public static class RunStateManager
    {
        private static readonly object sync =
            new object();

        private static string GetPath(
            string instanceId)
        {
            string sessionId =
                WeeklyRewardManager.SessionId;

            if (string.IsNullOrEmpty(sessionId) ||
                string.IsNullOrEmpty(instanceId))
            {
                return null;
            }

            Guid runId;

            try
            {
                runId = new Guid(instanceId);
            }
            catch (FormatException)
            {
                return null;
            }

            string directory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData
                ),
                "MiniMotorwaysAP"
            );

            directory = Path.Combine(
                directory,
                "RunStates"
            );

            directory = Path.Combine(
                directory,
                sessionId
            );

            Directory.CreateDirectory(directory);

            return Path.Combine(
                directory,
                runId.ToString("N") + ".txt"
            );
        }

        public static void Save(
            string instanceId,
            string city,
            int week,
            int skipped,
            int claimed)
        {
            try
            {
                lock (sync)
                {
                    string path = GetPath(instanceId);

                    if (path == null)
                        return;

                    string[] data =
                    {
                        city,
                        week.ToString(),
                        skipped.ToString(),
                        claimed.ToString()
                    };

                    string temporary = path + ".tmp";

                    File.WriteAllLines(
                        temporary,
                        data
                    );

                    if (File.Exists(path))
                    {
                        File.Replace(
                            temporary,
                            path,
                            null
                        );
                    }
                    else
                    {
                        File.Move(
                            temporary,
                            path
                        );
                    }

                    MelonLogger.Msg(
                        $"[AP SAVE] Saved {city} | " +
                        $"Week: {week} | " +
                        $"Skipped: {skipped}"
                    );
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP SAVE] Save failed: " +
                    ex.Message
                );
            }
        }

        public static bool TryLoad(
            string instanceId,
            string city,
            out int week,
            out int skipped,
            out int claimed)
        {
            week = 0;
            skipped = 0;
            claimed = 0;

            try
            {
                lock (sync)
                {
                    string path = GetPath(instanceId);

                    if (path == null ||
                        !File.Exists(path))
                    {
                        return false;
                    }

                    string[] data =
                        File.ReadAllLines(path);

                    if (data.Length != 4)
                        return false;

                    if (data[0] != city)
                        return false;

                    if (!int.TryParse(
                        data[1],
                        out week))
                    {
                        return false;
                    }

                    if (!int.TryParse(
                        data[2],
                        out skipped))
                    {
                        return false;
                    }

                    if (!int.TryParse(
                        data[3],
                        out claimed))
                    {
                        return false;
                    }

                    if (week < 1 ||
                        skipped < 0 ||
                        skipped > week ||
                        claimed < 0 ||
                        claimed > week)
                    {
                        return false;
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error(
                    "[AP SAVE] Load failed: " +
                    ex.Message
                );

                return false;
            }
        }
    }
}