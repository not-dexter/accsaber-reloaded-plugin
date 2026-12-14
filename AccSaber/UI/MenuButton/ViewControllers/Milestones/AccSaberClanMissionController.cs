using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using Zenject;

namespace AccSaber.UI.MenuButton.ViewControllers.Milestones
{
    [ViewDefinition(Consts.ResourcePaths.ACC_SABER_CLAN_MISSION_SCREEN)]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberClanMissionView.bsml")]
    internal class AccSaberClanMissionController : AccSaberMissionClickHandler<AccSaberMissionCell>, IInitializable, IDisposable
    {
        [Inject] private readonly AccSaberMilestoneViewController _asmvc = null!;
        [Inject] private readonly AccSaberLeaderboardViewController _aslvc = null!;
        [Inject] private readonly AccSaberStore _store = null!;

        private readonly AsyncLock _missionLock = new();

        private DateTime _lastUpdate = DateTime.MinValue, _experation = DateTime.MinValue;
        private bool _parsed = false;

        [UIComponent("clan-list")]
        private readonly MyCustomCellListTableData _clanList = null!;

        [UIComponent("personal-clan-list")]
        private readonly MyCustomCellListTableData _personalClanList = null!;

        [UIValue("active")]
        private bool Active
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged();
            }
        } = false;

        [UIValue("is-loading")]
        private bool IsLoading
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged(nameof(IsLoading));
                NotifyPropertyChanged(nameof(IsNotLoading));
            }
        }

        [UIValue("clan-time")]
        private string ClanTime
        {
            get;
            set
            {
                field = value;
                NotifyPropertyChanged();
            }
        } = string.Empty;

        [UIValue("is-not-loading")]
        private bool IsNotLoading => !IsLoading;

        [UIValue("clan-cells")]
        private readonly List<ICellDataSource> _clanCells = [];

        [UIValue("personal-clan-cells")]
        private readonly List<ICellDataSource> _personalClanCells = [];

        [UIAction("#post-parse")]
        private void PostParse() => _parsed = true;

        [UIAction("on-cell-click")]
        private new void OnCellClick(ICellDataSource data) => base.OnCellClick(data);

        private void TimerUpdate() => ClanTime = $"<color={ColorUtils.GREY}>Resets {_experation.ToRelativeTime(2).ToLower()}</color>";

        private void ForceShowMissions()
        {
            Active = true;
            _ = SetMissions(true);
        }

        public void HideMissions() => Active = false;

        public void ShowMissions()
        {
            Active = true;
            _ = SetMissions(false);
        }

        private async Task SetMissions(bool forceNewContent)
        {
            AsyncLock.Releaser? locker = await _missionLock.TryLockAsync();

            if (locker is null)
                return;

            using (locker.Value)
            {
                if (!IsLoading)
                    IsLoading = true;

                DateTime expiration = ((AccSaberMissionCell?)_clanCells.FirstOrDefault())?.Data.ExpiresAt ?? DateTime.MinValue;

                _clanCells.Clear();
                _personalClanCells.Clear();

                await _playerData.LoadTask;

                try
                {
                    List<AccSaberMission> missions = await _store.GetMissions(MissionPool.Clan, overrideCache: _lastUpdate < SerializationHandler.LastScoreTime);

                    _lastUpdate = DateTime.UtcNow;

                    while (forceNewContent && missions.First(mission => mission.MissionPool == MissionPool.Daily).ExpiresAt <= expiration)
                    {
                        await Task.Delay(15000);
                        missions = await _store.GetMissions(MissionPool.Clan);
                    }

                    bool setTime = false;

                    foreach (AccSaberMission post in missions)
                    {
                        if (post.MissionPool != MissionPool.Clan)
                            continue;

                        if (_parsed)
                        {
                            AccSaberBasicDifficulty? targetDiff = post.TargetMapDifficultyId is null ?
                                null : _serialHandler.GetDiffById(post.TargetMapDifficultyId.Value);

                            if (post.Personal)
                                _personalClanCells.Add(new AccSaberMissionCell(post, targetDiff));
                            else
                                _clanCells.Add(new AccSaberMissionCell(post, targetDiff));
                        }

                        if (!setTime)
                        {
                            _experation = post.ExpiresAt;
                            setTime = true;
                        }
                    }

                    _asmvc.UpdateTimer();

                    if (_parsed)
                    {
                        _clanList.Data = _clanCells;
                        _personalClanList.Data = _personalClanCells;
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.Error(e);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        public void Initialize()
        {
            _asmvc.OnTimerUpdate += TimerUpdate;
            _asmvc.OnDailyRefresh += ForceShowMissions;
        }

        public void Dispose()
        {
            _asmvc.OnTimerUpdate -= TimerUpdate;
            _asmvc.OnDailyRefresh -= ForceShowMissions;
        }
    }
}
