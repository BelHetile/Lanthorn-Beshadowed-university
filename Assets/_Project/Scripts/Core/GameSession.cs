using UnityEngine;

namespace ARTD.Core
{
    public enum GameMode
    {
        Campaign,
        Endless,
    }

    public static class GameSession
    {
        const string BestEndlessKey = "artd.best_endless_wave";

        public static GameMode mode = GameMode.Campaign;

        public static int bestEndlessWave
        {
            get => PlayerPrefs.GetInt(BestEndlessKey, 0);
            private set { PlayerPrefs.SetInt(BestEndlessKey, value); PlayerPrefs.Save(); }
        }

        public static bool ReportEndless(int wavesSurvived)
        {
            if (wavesSurvived <= bestEndlessWave)
                return false;
            bestEndlessWave = wavesSurvived;
            return true;
        }
    }
}
