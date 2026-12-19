using System;
using AccSaber.Utils.Misc.Interfaces;

namespace AccSaber.UI.ViewControllers.Helpers
{
    internal class AccSaberLeaderboardCounterInfo : ILeaderboardCounterInfo
    {
        public bool ForceShow { get; private set; }
        public int CurrentScore { get; set; }
        public bool ScoreBeaten { get; private set; }
        public (bool, TimeSpan)? ScoreBeatenInfo { get; private set; }

        public bool LoadUntilNextRefreshIfScoreBeaten(int score, bool overridePlayerScore, TimeSpan timeout = default)
        {
            ScoreBeaten = CurrentScore < score;

            if (ScoreBeaten)
                ScoreBeatenInfo = (overridePlayerScore, timeout);

            return ScoreBeaten;
        }

        public void RaiseForceShowFlag() => ForceShow = true;

        public void ClearFlags()
        {
            ForceShow = false;
            ScoreBeaten = false;
            ScoreBeatenInfo = null;
        }
    }
}
