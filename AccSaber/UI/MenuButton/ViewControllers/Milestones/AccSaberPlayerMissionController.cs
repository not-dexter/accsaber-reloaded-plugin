using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.Consts;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using TMPro;
using Zenject;

namespace AccSaber.UI.MenuButton.ViewControllers.Milestones
{

    [ViewDefinition(ResourcePaths.ACC_SABER_PLAYER_MISSION_SCREEN)]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberPlayerMissionView.bsml")]
    internal class AccSaberPlayerMissionController : AccSaberMissionClickHandler<AccSaberMissionCell>, IInitializable, IDisposable
    {
#pragma warning disable CS0414

        private bool _parsed = false;
        private DateTime _dailyRefreshDate, _weeklyRefreshDate, _lastUpdate = DateTime.UtcNow;

        private readonly AsyncLock _missionLock = new();

        public DateTime DailyRefreshDate => _dailyRefreshDate;

        [UIValue("active")]
        private bool Active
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

        [UIComponent("daily-list")]
        private readonly MyCustomCellListTableData _dailyList = null!;

        [UIValue("daily-cells")]
        private readonly List<ICellDataSource> _dailyCells = [];

#if !NEW_VERSION
        [UIComponent("daily-time-text")]
        private readonly TextMeshProUGUI _dailyTimeText = null!;
#endif

        [UIComponent("weekly-list")]
        private readonly MyCustomCellListTableData _weeklyList = null!;

        [UIValue("weekly-cells")]
        private readonly List<ICellDataSource> _weeklyCells = [];

        [UIComponent("weekly-time-text")]
        private readonly TextMeshProUGUI _weeklyTimeText = null!;

        [Inject] private readonly AccSaberStore _accSaberStore = null!;
        [Inject] private readonly AccSaberLeaderboardViewController _leaderboardViewController = null!;
        [Inject] private readonly AccSaberMilestoneViewController asmvc = null!;
        [Inject] private readonly MainThreadDispatcher _threadDispatcher = null!;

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

        [UIValue("is-not-loading")]
        private bool IsNotLoading => !IsLoading;

        [UIValue("daily-time")]
        private string DailyTime
        {
            get;
            set
            {
                field = value;
                NotifyPropertyChanged();
            }
        } = null!;

        [UIValue("weekly-time")]
        private string WeeklyTime
        {
            get;
            set
            {
                field = value;
                NotifyPropertyChanged();
            }
        } = null!;

        [UIAction("on-cell-click")]
        private new void OnCellClick(ICellDataSource data) => base.OnCellClick(data);

        [UIAction("#post-parse")]
        private void PostParse()
        {
            if (_parsed)
                return;

#if NEW_VERSION
            _weeklyTimeText.enableAutoSizing = true;
            _weeklyTimeText.fontSizeMin = 2.75f;
            _weeklyTimeText.fontSizeMax = 4f;
#endif

            _parsed = true;
        }

        private void TimerUpdate()
        {
            DailyTime = $"<color={ColorUtils.GREY}>Resets {_dailyRefreshDate.ToRelativeTime(2).ToLower()}</color>";
            WeeklyTime = $"<color={ColorUtils.GREY}>Resets {_weeklyRefreshDate.ToRelativeTime(3).ToLower()}</color>";

#if !NEW_VERSION
            void FontSizeFix()
            {
                _dailyTimeText.fontSize = 3f;
                _weeklyTimeText.fontSize = 3f;
            }

            _threadDispatcher.EnqueueAction(FontSizeFix);
#endif
        }

        public void HideMissions() => Active = false;

        public void ShowMissions()
        {
            Active = true;
            _ = SetMissions(false);
        }

        private void ForceShowMissions()
        {
            Active = true;
            _ = SetMissions(true);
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

                DateTime expiration = ((AccSaberMissionCell?)_dailyCells.FirstOrDefault())?.Data.ExpiresAt ?? DateTime.MinValue;

                _dailyCells.Clear();
                _weeklyCells.Clear();

                _leaderboardViewController.MissionTargets.Clear();

                await _playerData.LoadTask;

                try
                {
                    List<AccSaberMission> missions = await _accSaberStore.GetMissions(overrideCache: _lastUpdate < SerializationHandler.LastScoreTime);

                    _lastUpdate = DateTime.UtcNow;

                    while (forceNewContent && missions.First(mission => mission.MissionPool == MissionPool.Daily).ExpiresAt <= expiration)
                    {
                        await Task.Delay(15000);
                        missions = await _accSaberStore.GetMissions();
                    }

                    bool setDailyTime = false, setWeeklyTime = false;

                    foreach (AccSaberMission post in missions)
                    {
                        if (_parsed)
                        {
                            AccSaberBasicDifficulty? targetDiff = post.TargetMapDifficultyId is null ?
                                null : _serialHandler.GetDiffById(post.TargetMapDifficultyId.Value);

                            switch (post.MissionPool)
                            {
                                case MissionPool.Daily: _dailyCells.Add(new AccSaberMissionCell(post, targetDiff)); break;
                                case MissionPool.Weekly: _weeklyCells.Add(new AccSaberMissionCell(post, targetDiff)); break;
                            }
                        }

                        if (!setDailyTime && post.MissionPool == MissionPool.Daily)
                        {
                            _dailyRefreshDate = post.ExpiresAt;
                            setDailyTime = true;
                        }

                        if (!setWeeklyTime && post.MissionPool == MissionPool.Weekly)
                        {
                            _weeklyRefreshDate = post.ExpiresAt;
                            setWeeklyTime = true;
                        }

                        if (post.TargetPlayerId is not null && post.TargetMapDifficultyId is not null)
                            _leaderboardViewController.MissionTargets.Add((post.TargetPlayerId, post.TargetMapDifficultyId.Value));
                    }

                    asmvc.UpdateTimer();

                    if (_parsed)
                    {
                        _dailyList.Data = _dailyCells;
                        _weeklyList.Data = _weeklyCells;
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
            asmvc.OnTimerUpdate += TimerUpdate;
            asmvc.OnDailyRefresh += ForceShowMissions;
        }

        public void Dispose()
        {
            asmvc.OnTimerUpdate -= TimerUpdate;
            asmvc.OnDailyRefresh -= ForceShowMissions;
        }

    }
}
