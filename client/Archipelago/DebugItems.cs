using MelonLoader;
using System.Collections.Generic;

namespace MiniMotorwaysAP.Archipelago
{
    public static class DebugItems
    {
        public static bool Enabled = false;

        private static readonly HashSet<int> attempted =
            new HashSet<int>();

        public static void CheckScore(int score)
        {
            if (!Enabled ||
                GameState.CurrentMode != "Normal" ||
                GameState.CurrentCity != "LosAngeles")
                return;

            switch (score)
            {
                case 3:
                    GiveOnce(score, "Concrete", 10);
                    break;

                case 5:
                    GiveOnce(score, "Motorway", 1);
                    break;

                case 7:
                    GiveOnce(score, "Bridge", 1);
                    break;

                case 10:
                    GiveOnce(score, "Roundabout", 1);
                    break;

                case 15:
                    GiveOnce(score, "TrafficLight", 2);
                    break;

                case 20:
                    GiveOnce(score, "Tunnel", 1);
                    break;
            }
        }

        private static void GiveOnce(
            int score,
            string item,
            int quantity)
        {
            if (!attempted.Add(score))
                return;

            MelonLogger.Msg(
                $"[AP DEBUG] Testing {item} x{quantity}"
            );

            ItemManager.GiveItem(item, quantity);
        }
    }
}