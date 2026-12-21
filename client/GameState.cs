using MelonLoader;

namespace MiniMotorwaysAP
{
    public static class GameState
    {
        public static string CurrentCity = "Unknown";
        public static string CurrentMode = "Unknown";

        public static int CurrentScore = 0;

        public static void StartRun(
            string city,
            string mode)
        {
            CurrentCity = city;
            CurrentMode = mode;
            CurrentScore = 0;

            MelonLogger.Msg("================================");
            MelonLogger.Msg("[AP] New run started");
            MelonLogger.Msg($"[AP] City: {CurrentCity}");
            MelonLogger.Msg($"[AP] Mode: {CurrentMode}");
            MelonLogger.Msg("================================");
        }

        public static void UpdateScore(int score)
        {
            CurrentScore = score;

            MelonLogger.Msg(
                $"[AP] {CurrentCity} | Score: {score}"
            );

            Archipelago.LocalServer.Send(
                $"SCORE {CurrentCity} {score}"
            );

            Archipelago.LocationManager.CheckScore(
                CurrentCity,
                score
            );
        }

        public static void ResetScore()
        {
            CurrentScore = 0;

            MelonLogger.Msg("[AP] Score reset.");
        }
    }
}