using System;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Configuration;
using AccSaber.Models;
using AccSaber.UI.MenuButton;
using AccSaber.UI.MenuButton.ViewControllers;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Misc.Interfaces;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using UnityEngine;
using Zenject;

namespace AccSaber.Utils.Abstract
{
    internal abstract class AccSaberMissionClickHandler<T> : SafeNotifyPropertyChanged, AccSaberNotificationModal.IPopup where T : IMissionCell
    {
        [Inject] protected internal readonly APIHandler _api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] protected internal readonly Throttler _throttler = null!;
        [Inject] protected internal readonly AccSaberMainFlowCoordinator _parentFlowCoordinator = null!;
        [Inject] protected internal readonly LevelUtils _levelUtils = null!;
        [Inject] protected internal readonly PlaylistUtils _playlistUtils = null!;
        [Inject] protected internal readonly PlayerSocialLife _playerData = null!;
        [Inject] protected internal readonly SerializationHandler _serialHandler = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] protected internal readonly PluginConfig _config = null!;
        [Inject] protected internal readonly AccSaberNotificationModal _asnm = null!;

        [UIObject("container")]
        protected readonly GameObject _container = null!;

        [UIValue("active")]
        protected bool Active
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged(nameof(Active));
            }
        } = false;

        public void PopupSuccess(object cell)
        {
            if (cell is T missionCell)
                _ = GoToMission(missionCell);
        }

        protected void OnCellClick(ICellDataSource data)
        {
            if (!_config.DisablePopups)
            {
                if (data is not T cell)
                    return;

                string prompt;

                switch (cell.Data.Type)
                {
                    case (>= MissionType.ACC_ON_MAP and <= MissionType.STREAK_ON_MAP) or MissionType.COMEBACK_PB:
                        prompt = "Would you like to go to this map?";
                        break;
                    case
                        MissionType.PLAY_N_MAPS or
                        MissionType.XP_IN_WINDOW or
                        MissionType.PB_ABOVE_THRESHOLD or
                        MissionType.STREAK_N_IN_CATEGORY or
                        MissionType.SCORES_N or
                        (> MissionType.SNIPE_RIVAL_ANY_MAP and <= MissionType.PB_RANKED_BEFORE_N): // SNIPE_RIVAL_ANY_MAP is not implemented
                        prompt = "Would you like to go to this Playlist?";
                        break;
                    default: return; // ignore: CAMPAIGN_COMPLETE_N
                }

                _ = _asnm.ShowModal(_container.transform, this, data, _parentFlowCoordinator, prompt);
            }
            else
                PopupSuccess(data);
        }

        protected async Task GoToMission(T cell)
        {
            if (cell.Data.Category is null)
            {
                Plugin.Log.Warn("Cannot go to mission as the category is null");
                return;
            }

            void CloseMenu() => _parentFlowCoordinator.CloseToMainMenu();

            switch (cell.Data.Type)
            {
                case (>= MissionType.ACC_ON_MAP and <= MissionType.STREAK_ON_MAP) or MissionType.COMEBACK_PB:
                    _ = _levelUtils.GoToSong(cell.Data.TargetMapDifficultyId!.Value, cell.Data.TargetPlayerId, CloseMenu, cell.UpdateStatus);
                    break;
                case MissionType.PLAY_N_MAPS or MissionType.SCORES_N or MissionType.STREAK_N_IN_CATEGORY:
                    _ = _levelUtils.LoadPlaylist(cell.Data.Category.Value, CloseMenu, cell.UpdateStatus);
                    break;
                case MissionType.PB_ABOVE_THRESHOLD:
                    _ = _levelUtils.LoadPlaylistAp(cell.Data.Category.Value, _playerData.PlayerID!, cell.Data.TargetThresholdAp!.Value, ComparisonType.GTE, CloseMenu, cell.UpdateStatus);
                    break;
                case MissionType.XP_IN_WINDOW or MissionType.STREAK_SUM_N or MissionType.AP_GAIN_OVERALL:
                    _ = _levelUtils.LoadPlaylist(APCategory.Overall, CloseMenu, cell.UpdateStatus);
                    break;
                case MissionType.SNIPE_RIVAL_ANY_MAP:
                    // Cannot be done really at all, would have to load 1000s of scores even if a player has like 2 rivals.
                    _ = _levelUtils.LoadPlaylist(APCategory.Overall, CloseMenu, cell.UpdateStatus);
                    break;
                case MissionType.BATCH_PLAY_N:
                    async Task LoadBatch()
                    {
                        AccSaberPagedContent<AccSaberBatch>? batchData = await _api.CallAPI_Json<AccSaberPagedContent<AccSaberBatch>>(
                            string.Format(HelpfulPaths.APAPI_BATCHES, 0, 1) + "&sort=releasedAt,desc", _throttler);

                        if (batchData is null || batchData.Content is null)
                            return;

                        AccSaberBatch batch = batchData.Content.First();

                        string filename = $"accsaber-reloaded-{AccSaberPlaylistModalController.FilenameEscapeRegex.Replace(batch.Name, "-")}";
                        string playlistName = $"Accsaber {batch.Name}";

                        await _levelUtils.LoadPlaylist(filename, playlistName, _playlistUtils.GetPlaylistData(batch.Difficulties.Select(diff => diff.DifficultyId)), null, CloseMenu, cell.UpdateStatus);
                    }

                    _ = LoadBatch();
                    break;
                case MissionType.PB_RANKED_BEFORE_N:
                    DateTime before = cell.Data.TargetRankedBefore!.Value;
                    string beforeStr = $"{before.Day}-{before.Month}-{before.Year}";

                    _ = _levelUtils.LoadPlaylist(
                        $"accsaber-reloaded-{beforeStr}",
                        $"Maps Ranked Before {beforeStr}",
                        _playlistUtils.GetPlaylistData(_serialHandler.CachedDifficulties.Where(diff => diff.RankedAt < before && diff.RankedAt != default).Select(diff => diff.DifficultyId)),
                        null,
                        CloseMenu,
                        cell.UpdateStatus);
                    break;
                    // CAMPAIGN_COMPLETE_N (cannot generate a playlist for a campaign)
            }
        }

        public void HideMissions() => Active = false;

        public void ShowMissions()
        {
            Active = true;
            _ = SetMissions(false);
        }

        protected void ForceShowMissions()
        {
            Active = true;
            _ = SetMissions(true);
        }

        protected abstract Task SetMissions(bool forceNewContent);
    }
}
