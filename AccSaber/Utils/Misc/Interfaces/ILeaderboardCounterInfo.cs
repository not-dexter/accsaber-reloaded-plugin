using System;
using System.Diagnostics.CodeAnalysis;

namespace AccSaber.Utils.Misc.Interfaces
{
    internal interface ILeaderboardCounterInfo
    {
        public bool ForceShow { get; }

        public int CurrentScore { get; set; }

        [MemberNotNullWhen(true, nameof(ScoreBeatenInfo))]
        public bool ScoreBeaten { get; }

        public (bool, TimeSpan)? ScoreBeatenInfo { get; }

        bool LoadUntilNextRefreshIfScoreBeaten(int score, bool overridePlayerScore, TimeSpan timeout = default);

        void RaiseForceShowFlag();

        void ClearFlags();
    }
}
