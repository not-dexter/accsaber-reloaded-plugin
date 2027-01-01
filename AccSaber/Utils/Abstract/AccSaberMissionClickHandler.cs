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
using AccSaber.Utils.Misc.Thresholds;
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

                GenericMissionType? mission = cell.Data.Type?.Convert();

                switch (mission)
                {
                    case var m when (m & (GenericMissionType.SongMission | GenericMissionType.GenericMission)) > 0:
                        prompt = "Would you like to go to this map?";
                        break;
                    case var m when (m & (GenericMissionType.SongMission | GenericMissionType.NonGenericMission)) == 0:
                        prompt = "Would you like to go to this Playlist?";
                        break;
                    default: return;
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

            if (cell.Data.Type is null)
            {
                Plugin.Log.Warn("cell mission type is null, this should not be possible.");
                return;
            }

            GenericMissionType mission = cell.Data.Type.Value.Convert();

            if ((mission & GenericMissionType.GenericMission) > 0)
            {
                bool hasTarget = (mission & GenericMissionType.TargetPlayer) > 0;
                string? targetPlayerId = hasTarget ? cell.Data.TargetPlayerId : null;

                if (hasTarget && targetPlayerId is null)
                {
                    Plugin.Log.Warn("The mission is expecting a target when the target player id is null. Please report this mission: " + cell.Data.Type.ToString());
                    hasTarget = false;
                }

                if ((mission & GenericMissionType.SongMission) > 0)
                {
                    if (cell.Data.TargetMapDifficultyId is null)
                    {
                        Plugin.Log.Warn($"Target map difficulty ID is null for mission type: {cell.Data.Type}. This should not be possible!");
                        return;
                    }

                    _ = _levelUtils.GoToSong(cell.Data.TargetMapDifficultyId.Value, targetPlayerId, CloseMenu, cell.UpdateStatus);
                    return;
                }

                APCategory category = (mission & GenericMissionType.PlaylistCategory) > 0 ? cell.Data.Category.Value : APCategory.Overall;

                bool apPlaylist = (mission & GenericMissionType.PlaylistAp) > 0;
                bool playedAfterPlaylist = (mission & GenericMissionType.PlaylistLastPlayed) > 0;

                if (hasTarget || apPlaylist || playedAfterPlaylist)
                {
                    await _playerData.LoadTask;

                    if (_playerData.PlayerID is null)
                    {
                        Plugin.Log.Warn("Player Id is null here somehow, something went wrong loading player data. Try restarting your game.");
                        Plugin.Log.Warn("If the issue persists, please report the bug to the Discord.");
                        return;
                    }
                }

                if (apPlaylist)
                {
                    if (cell.Data.TargetThresholdAp is null)
                    {
                        Plugin.Log.Warn($"Target threshold AP is null for mission type: {cell.Data.Type}. This should not be possible!");
                        return;
                    }

                    // PlayerID is null checked earlier, so the force null cast is fine here.
                    _ = _levelUtils.LoadPlaylistAp(cell.Data.Category.Value, _playerData.PlayerID!, cell.Data.TargetThresholdAp.Value, ComparisonType.GTE, CloseMenu, cell.UpdateStatus);
                    return;
                }

                if (playedAfterPlaylist)
                {
                    // PlayerID is null checked earlier, so the force null cast is fine here.
                    if (cell.Data.TargetPlayedRange is not null)
                        _ = _levelUtils.LoadPlaylist(category, _playerData.PlayerID!, cell.Data.TargetPlayedRange.ToThreshold(), CloseMenu, cell.UpdateStatus);
                    else
                        // Here, we just use min date value as not having any played range means we just want all played maps.
                        _ = _levelUtils.LoadPlaylist(category, _playerData.PlayerID!, DateTime.MinValue, ComparisonType.GTE, CloseMenu, cell.UpdateStatus);
                    return;
                }

                if ((mission & GenericMissionType.PlaylistLastRanked) > 0)
                {
                    if (cell.Data.TargetRankedBefore is null && cell.Data.TargetRankedAfter is null)
                    {
                        _ = _levelUtils.LoadPlaylist(category, new ThresholdList<DateTime>(new Threshold<DateTime>(DateTime.UtcNow, ComparisonType.GTE)), CloseMenu, cell.UpdateStatus);
                    }
                    else
                    {
                        if (cell.Data.TargetRankedRange is null)
                            Plugin.Log.Warn($"Target ranked range is null for mission type: {cell.Data.Type}. This should not be possible!");
                        else
                            _ = _levelUtils.LoadPlaylist(category, cell.Data.TargetRankedRange.ToThreshold(), CloseMenu, cell.UpdateStatus);
                    }

                    return;
                }

                if (hasTarget)
                    // Both PlayerID and targetPlayerId are null checked before this, so force null casting here will not cause an issue.
                    _ = _levelUtils.LoadPlaylist(_playerData.PlayerID!, targetPlayerId!, category, CloseMenu, cell.UpdateStatus);
                else
                    _ = _levelUtils.LoadPlaylist(category, CloseMenu, cell.UpdateStatus);

                return;
            }

            switch (cell.Data.Type)
            {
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
                    // CAMPAIGN_COMPLETE_N (cannot generate a playlist for a campaign currently)
                    // MISSIONS_COMPLETE_N (cannot generate a playlist for missions currently)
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
