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

                return index switch
                {
                    0 => "challenge_1",
                    1 => "challenge_2",
                    2 => "challenge_3",
                    _ => null,
                };

            }

            if (ChallengePatch.ChallengeType != "None")
                return null;

            return CurrentMode switch
            {
                "Normal" => "normal",
                "Expert" => "expert",
                _ => null,
            };

        }

        public static void StartRun(string city, string mode)
        {
            CurrentCity = city;
            CurrentMode = mode;
            CurrentScore = 0;
            MelonLogger.Msg($"[AP] Run started | {city} | {mode}");
        }

        public static void UpdateScore(int score)
        {
            CurrentScore = score;
            string mode = GetAPMode();

            if (mode == null)
                return;

            LocalServer.Send($"SCORE {CurrentCity} {mode} {score}");
        }

        public static void ResetScore()
        {
            CurrentScore = 0;
        }
    }
}