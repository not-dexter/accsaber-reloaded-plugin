using System;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Models;
using AccSaber.Models.PlayerModels;
using AccSaber.ScoreTracking;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Misc.Interfaces;
using Zenject;

namespace AccSaber.Managers.Helpers
{
    internal class AccSaberScoreCounterStore : IScoreCounterStore
    {
        [Inject] private readonly PlayerSocialLife _playerInfo = null!;
        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler _throttler = null!;
        [Inject] private readonly AccsaberAPI _accApi = null!;
        [Inject] private readonly SerializationHandler _serialHandler = null!;

        public event Action? OnUpdatingFromAccSaberAPI;

        public event Action<bool>? OnUpdatedFromAccSaberAPI;

        public event Action<AccSaberScoreResults>? OnScoreSubmitCall;

#if NEW_VERSION
        public BeatmapKey CurrentKey { get; set; }
        public BeatmapLevel? CurrentLevel { get; set; }
#else
        public IDifficultyBeatmap CurrentLevel { get; set; } = null!;
#endif
        public string CurrentHash { get; set; } = null!;

        public AccSaberPlayer? CurrentUser { get; set; }

        public AccSaberBasicDifficulty? CurrentRankedMap { get; set; }

        public async Task<AccSaberBasicDifficulty?> GetCurrentMap()
        {
            if (CurrentRankedMap is not null)
                return CurrentRankedMap;

            try
            {
                AccSaberRankedMap? map = await _api.CallAPI_Json<AccSaberRankedMap>(string.Format(HelpfulPaths.APAPI_HASH, CurrentHash), _throttler);

                if (map is null)
                    return null;

                _serialHandler.SetMapWithHash(CurrentHash, map);

                AccSaberBasicDifficulty? outp = null;

                foreach (AccSaberBasicDifficulty diff in map.Difficulties)
                {
#if NEW_VERSION
                    if (diff.Difficulty == CurrentKey.difficulty)
                        outp = diff;
#else
                    if (diff.Difficulty == CurrentLevel.difficulty)
                        outp = diff;
#endif

                    _serialHandler.SetDiffWithId(diff.DifficultyId, diff);
                }

                return outp;
            }
            catch (Exception ex)
            {
                Plugin.Log.Error($"Issue URL: {string.Format(HelpfulPaths.APAPI_HASH, CurrentHash)}");
                Plugin.Log.Error("There was an error getting map information: " + ex);
                return null;
            }
        }

        public async Task UpdateAccSaberInfo()
        {
            OnUpdatingFromAccSaberAPI?.Invoke();

            await _playerInfo.LoadTask;

            if (_playerInfo.PlayerID is null)
            {
                Plugin.Log.Error("PlayerID not found.");
                return;
            }

            AccSaberPlayer? newOverall = await _accApi.GetPlayerInfo(_playerInfo.PlayerID, true, false);

            // Check if the data fetched is the same as what we already have cached
            // Saves us from calling the API three more times for the True, Standard and Tech user categories.
            if (UnityEngine.Mathf.Approximately(newOverall?.GetStat(APCategory.Overall)?.AP ?? -1f, CurrentUser?.GetStat(APCategory.Overall)?.AP ?? -1f))
            {
                OnUpdatedFromAccSaberAPI?.Invoke(false);
                return;
            }

            CurrentUser = newOverall;

            OnUpdatedFromAccSaberAPI?.Invoke(true);
        }

        public async Task<AccSaberPlayer> GetCurrentUserAsync()
        {
            if (CurrentUser is not null)
                return CurrentUser;

            await UpdateAccSaberInfo();

            return CurrentUser!;
        }

        void IScoreCounterStore.RaiseScoreSubmitCall(AccSaberScoreResults results) => OnScoreSubmitCall?.Invoke(results);
    }
}
