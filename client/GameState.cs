using MelonLoader;
using MiniMotorwaysAP.Archipelago;
using MiniMotorwaysAP.Patches;

namespace MiniMotorwaysAP
{
    public static class GameState
    {
        public static string CurrentCity = "Unknown";
        public static string CurrentMode = "Unknown";

        public static int CurrentScore = 0;

        public static string GetAPMode()
        {
            if (ChallengePatch.ChallengeType == "City")
            {
                int index = ChallengePatch.ChallengeIndex;

                switch (index)
                {
                    case 0:
                        return "challenge_1";

                    case 1:
                        return "challenge_2";

                    case 2:
                        return "challenge_3";

                    default:
                        return null;
                }
            }

            if (ChallengePatch.ChallengeType != "None")
                return null;

            switch (CurrentMode)
            {
                case "Normal":
                    return "normal";

                case "Expert":
                    return "expert";

                default:
                    return null;
            }
        }

        public static void StartRun(string city, string mode)
        {
            CurrentCity = city;
            CurrentMode = mode;
            CurrentScore = 0;

            MelonLogger.Msg(
                $"[AP] Run started | {city} | {mode}"
            );
        }

        public static void UpdateScore(int score)
        {
            CurrentScore = score;

            string mode = GetAPMode();

            if (mode == null)
                return;

            LocalServer.Send(
                $"SCORE {CurrentCity} {mode} {score}"
            );
        }

        public static void ResetScore()
        {
            CurrentScore = 0;
        }
    }
}