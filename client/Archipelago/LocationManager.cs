using MelonLoader;
using System.Collections.Generic;

namespace MiniMotorwaysAP.Archipelago
{
    public static class LocationManager
    {
        private static readonly int[] ScoreThresholds =
        {
            1,
            5,
            10,
            25,
            50,
            100,
            250,
            500,
            750,
            1000,
            1500,
            2000,
            2500,
            3000
        };

        private static readonly HashSet<string>
            CompletedLocations = new HashSet<string>();

        public static void CheckScore(
            string city,
            int score)
        {
            if (string.IsNullOrEmpty(city) ||
                city == "Unknown")
            {
                return;
            }

            foreach (int threshold in ScoreThresholds)
            {
                if (score < threshold)
                    continue;

                string location =
                    $"{city} - {threshold} Trips";

                if (!CompletedLocations.Add(location))
                    continue;

                CompleteLocation(location);
            }
        }

        private static void CompleteLocation(string location)
        {
            MelonLogger.Msg("================================");

            MelonLogger.Msg(
                "[AP CHECK] " + location
            );

            LocalServer.Send(
                "CHECK " + location
            );

            MelonLogger.Msg("================================");
        }
    }
}