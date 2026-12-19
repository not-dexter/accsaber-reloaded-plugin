using System;
using System.Threading.Tasks;
using AccSaber.Models;
using AccSaber.Models.PlayerModels;
using AccSaber.ScoreTracking;

namespace AccSaber.Utils.Misc.Interfaces
{
    internal interface IScoreCounterStore
    {
        public event Action? OnUpdatingFromAccSaberAPI;

        public event Action<bool>? OnUpdatedFromAccSaberAPI;

        /// <summary>
        /// Called whenever the ScoreCounter tries to submit a score.
        /// </summary>
        public event Action<AccSaberScoreResults>? OnScoreSubmitCall;

#if NEW_VERSION
        BeatmapKey CurrentKey { get; internal set; }
        BeatmapLevel? CurrentLevel { get; internal set; }
#else
        IDifficultyBeatmap CurrentLevel { get; internal set; }
#endif
        string CurrentHash { get; internal set; }

        AccSaberPlayer? CurrentUser { get; internal set; }

        AccSaberBasicDifficulty? CurrentRankedMap { get; internal set; }

        Task<AccSaberBasicDifficulty?> GetCurrentMap();

        Task<AccSaberPlayer> GetCurrentUserAsync();

        Task UpdateAccSaberInfo();

        internal void RaiseScoreSubmitCall(AccSaberScoreResults results);
    }
}
