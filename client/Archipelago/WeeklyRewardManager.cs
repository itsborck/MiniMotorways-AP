using System;
using System.Collections.Generic;
using MelonLoader;

namespace MiniMotorwaysAP.Archipelago
{
    public static class WeeklyRewardManager
    {
        private static readonly object sync = new object();

        private static Dictionary<string, int> rewards =
            new Dictionary<string, int>();

        private static Dictionary<string, int> pending;

        private static int startingRewards;
        private static int pendingStartingRewards;

        private static bool active;

        private static string GetKey(
            string city,
            string mode)
        {
            return city + "|" + mode.ToLowerInvariant();
        }

        private static string sessionId = "";
        private static string pendingSessionId = "";

        public static void BeginSync(
            int starting,
            string id)
        {
            lock (sync)
            {
                pending = new Dictionary<string, int>();

                pendingStartingRewards =
                    Math.Max(0, starting);

                pendingSessionId = id;
            }
        }

        public static string SessionId
        {
            get
            {
                lock (sync)
                {
                    return active ? sessionId : "";
                }
            }
        }

        public static void SetRewards(
            string city,
            string mode,
            int count)
        {
            lock (sync)
            {
                if (pending == null)
                    return;

                pending[GetKey(city, mode)] =
                    Math.Max(0, count);
            }
        }

        public static void EndSync()
        {
            lock (sync)
            {
                if (pending == null)
                    return;

                rewards = pending;
                pending = null;

                startingRewards = pendingStartingRewards;

                sessionId = pendingSessionId;
                active = true;

                MelonLogger.Msg(
                    "[AP WEEKLY] Inventory synchronized."
                );

                MelonLogger.Msg(
                    $"[AP WEEKLY] Starting rewards: {startingRewards}"
                );

                foreach (var entry in rewards)
                {
                    MelonLogger.Msg(
                        $"[AP WEEKLY] {entry.Key} | " +
                        $"Received: {entry.Value} | " +
                        $"Total: {entry.Value + startingRewards}"
                    );
                }
            }
        }

        public static int GetRewards(
            string city,
            string mode)
        {
            lock (sync)
            {
                int count;

                rewards.TryGetValue(
                    GetKey(city, mode),
                    out count
                );

                return startingRewards + count;
            }
        }

        public static bool CanReceiveReward(
            string city,
            string mode,
            int completedWeek)
        {
            lock (sync)
            {
                if (!active || completedWeek < 1)
                    return true;

                return completedWeek <=
                    GetRewards(city, mode);
            }
        }

        public static void Disconnect()
        {
            lock (sync)
            {
                active = false;

                sessionId = "";
                pendingSessionId = "";

                startingRewards = 0;
                pendingStartingRewards = 0;

                rewards.Clear();
                pending = null;
            }
        }
    }
}