using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Configuration;
using AccSaber.Consts;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.Models.PlayerModels;
using AccSaber.UI.MenuButton.ViewControllers.Objectives.Missions;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccsaberLeaderboard.UI.Components;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using HMUI;
using IPA.Utilities;
using IPA.Utilities.Async;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace AccSaber.UI.MenuButton.ViewControllers.Objectives.Milestones
{
    [ViewDefinition(ResourcePaths.ACC_SABER_MILESTONE_VIEW)]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberMilestoneView.bsml")]
    internal class AccSaberMilestoneViewController : Utils.Safety.BSMLSafeAutomaticViewController, AccSaberNotificationModal.IPopup
    {
        private static readonly Dictionary<Guid, AccSaberFullMilestone> MilestoneCache = [];

        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler _throttler = null!;

        private IEnumerator? _updateTimeRoutine;
        private CancellationTokenSource? TimeUpdaterCanceller = null;

        public event Action? OnTimerUpdate;

        public event Action? OnDailyRefresh;

        private bool _parsed;
        private CategoryTab _currentTab;
        private MilestoneTab _currentMilestoneTab = 0;
        private int _currentMissionTab = 0;

        private CategoryTab CurrentTab
        {
            get => _currentTab;
            set
            {
                _currentTab = value;
                NotifyPropertyChanged(nameof(IsMilestoneTab));
                NotifyPropertyChanged(nameof(IsMissionTab));
                NotifyPropertyChanged(nameof(IsMissionEventsTab));
                NotifyPropertyChanged(nameof(ContainerOffset));
                NotifyPropertyChanged(nameof(ContainerWidth));
            }
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);

            if (firstActivation)
            {
                // fix some elements being out of bounds and impossible to interact with
                RectTransform rectTransform = GetComponent<RectTransform>();
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.sizeDelta = new Vector2(150f, 75f);
                rectTransform.ForceUpdateRectTransforms();
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.localPosition = Vector3.zero;
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
            }
        }

        private readonly AsyncLock milestoneLock = new();

        [Inject] private readonly AccSaberStore accSaberStore = null!;
        [Inject] private readonly AccSaberMainFlowCoordinator parentFlowCoordinator = null!;
        [Inject] private readonly AccSaberPlaylistSettingsModalController aspsmc = null!;
        [Inject] private readonly AccSaberPlayerMissionController playerMission = null!;
        [Inject] private readonly AccSaberEventMissionController eventMission = null!;
        [Inject] private readonly AccSaberClanMissionController clanMission = null!;
        [Inject] private readonly AccSaberNotificationModal asnm = null!;
        [Inject] private readonly LevelUtils levelUtils = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly PluginConfig PC = null!;
        [Inject] private readonly PlayerSocialLife playerInfo = null!;
        [Inject] private readonly SerializationHandler _serialHandler = null!;

        private List<AccSaberMilestone> _milestones = null!;

        private AccSaberEventResponse? CurrentEvent => _serialHandler.CurrentEvent;

        [UIObject("container")]
        private readonly GameObject _container = null!;

        [UIObject("content-container")]
        private readonly GameObject _contentContainer = null!;

        [UIComponent("milestone-list")]
        private readonly CustomCellListTableData _milestonesList = null!;

        [UIComponent("clan-tag")]
        private readonly Tab _clanTag = null!;

        [UIValue("milestone-cells")]
        private readonly List<object> _milestoneCells = [];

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

        [UIValue("player-in-clan")]
        private bool PlayerInClan
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged();
                _clanTag.IsVisible = value;
            }
        } = false;

        [UIValue("is-not-loading")]
        private bool IsNotLoading => !IsLoading;

        [UIValue("milestone-cell")]
        private string MilestoneCellBsml => Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.ACC_SABER_MILESTONE_CELL);

        [UIValue("is-milestone-tab")]
        private bool IsMilestoneTab => CurrentTab == CategoryTab.Milestones;

        [UIValue("is-mission-tab")]
        private bool IsMissionTab => CurrentTab == CategoryTab.Missions;

        [UIValue("is-mission-tab-events")]
        private bool IsMissionEventsTab => CurrentTab == CategoryTab.Missions && CurrentEvent is not null;

        [UIValue("container-offset")]
        private float ContainerOffset => CurrentTab == CategoryTab.Missions ? 7.5f : 0f;

        [UIValue("container-width")]
        private float ContainerWidth => CurrentTab == CategoryTab.Missions ? 135f : 120f;

        private enum CategoryTab
        {
            Missions,
            Milestones,
            Clan
        }

        private enum MilestoneTab
        {
            Progress,
            Completed
        }

        [UIAction("#post-parse")]
        private void Parsed()
        {
            if (!_parsed)
                _parsed = true;

            VersionUtils.Parse(ResourcePaths.ACC_SABER_PLAYLIST_SETTINGS_MODAL, _container, aspsmc);
            VersionUtils.Parse(ResourcePaths.ACC_SABER_PLAYER_MISSION_SCREEN, _contentContainer, playerMission);
            VersionUtils.Parse(ResourcePaths.ACC_SABER_EVENT_MISSION_SCREEN, _contentContainer, eventMission);
            VersionUtils.Parse(ResourcePaths.ACC_SABER_CLAN_MISSION_SCREEN, _contentContainer, clanMission);

            if (!_milestonesList.TableView().canSelectSelectedCell)
                _milestonesList.TableView().SetField("_canSelectSelectedCell", true);

            CurrentTab = 0;

            _ = SetMilestones(0);

            async Task UpdateEventTab()
            {
                await _serialHandler.InitTask;
                _mainThreadDispatcher.EnqueueAction(() =>
                {
                    NotifyPropertyChanged(nameof(IsMissionEventsTab));
                    _container.SetActive(true);
                });
            }

            async Task CheckForClan()
            {
                AccSaberPlayer player = await accSaberStore.GetCurrentUserAsync();
                _mainThreadDispatcher.EnqueueAction(() => PlayerInClan = player.Clan is not null);
            }

            _ = UpdateEventTab().ContinueWith(_ => CheckForClan());
        }

#pragma warning disable IDE0060 // index is needed for this function to be called correctly.
        [UIAction("category-tab-selected")]
        private void CategoryTabSelected(SegmentedControl segmentedControl, int index)
        {
            CurrentTab = (CategoryTab)index;

            UpdateTabs();
        }

        [UIAction("milestone-tab-selected")]
        private void MilestoneTabSelected(SegmentedControl segmentedControl, int index)
        {
            _currentMilestoneTab = (MilestoneTab)index;

            _ = SetMilestones(_currentMilestoneTab);
        }

        [UIAction("missions-tab-selected")]
        private void MissionsTabSelected(SegmentedControl segmentedControl, int index)
        {
            _currentMissionTab = index;

            UpdateMissionTab();
        }

        [UIAction("milestone-selected")]
        private void MilestoneSelected(TableView table, object cellObj)
        {
            if (PC.DisablePopups)
                PopupSuccess(cellObj);
            else
                _ = asnm.ShowModal(_container.transform, this, cellObj, parentFlowCoordinator, "Would you like to go to this Playlist?");
        }
#pragma warning restore IDE0060

        [UIAction("show-playlist-settings")]
        private void ShowPlaylistSettings() => aspsmc.Show();

        private void UpdateMissionTab()
        {
            playerMission.HideMissions();
            eventMission.HideMissions();
            clanMission.HideMissions();

            switch (_currentMissionTab)
            {
                case 0:
                    playerMission.ShowMissions();
                    break;
                case 1:
                    eventMission.ShowMissions();
                    break;
                case 2:
                    clanMission.ShowMissions();
                    break;
            }
        }

        private static readonly Regex ApRegex = new(@"(?<=\W|^)[Aa][Pp](?=\W|$)");

        public void PopupSuccess(object cellObj)
        {
            if (cellObj is not MilestoneCell cell || cell.data.Category is null)
                return;

            void CloseMenu() => parentFlowCoordinator.CloseToMainMenu();

            if (cell.data.TargetValue < 1f) // This should handle all accuracy milestones
                _ = levelUtils.LoadPlaylistAcc(cell.data.Category.Value, playerInfo.PlayerID!, cell.data.TargetValue, ComparisonType.LT, CloseMenu, cell.UpdateStatus);
            else if (ApRegex.Match(cell.data.Description).Success)
            {
                async Task ApTask()
                {
                    if (!MilestoneCache.TryGetValue(cell.data.MilestoneId, out AccSaberFullMilestone? milestone))
                    {
                        milestone = await _api.CallAPI_Json<AccSaberFullMilestone>(string.Format(HelpfulPaths.APAPI_MILESTONE_ID, cell.data.MilestoneId), _throttler);
                        if (milestone is not null)
                            MilestoneCache.Add(cell.data.MilestoneId, milestone);
                    }

                    if (milestone is null || milestone.QuerySpec.Having is null || milestone.QuerySpec.Having.Operator is null || !milestone.QuerySpec.From.Equals("scores", StringComparison.OrdinalIgnoreCase))
                    {
                        await levelUtils.LoadPlaylist(cell.data.Category.Value, CloseMenu, cell.UpdateStatus);
                        return;
                    }

                    await levelUtils.LoadPlaylistAp(cell.data.Category.Value, playerInfo.PlayerID!, cell.data.TargetValue, milestone.QuerySpec.Having.Operator.FromComparisonString().Flip(), CloseMenu, cell.UpdateStatus);
                }

                _ = ApTask();
            }
            else
                _ = levelUtils.LoadPlaylist(cell.data.Category.Value, CloseMenu, cell.UpdateStatus);
        }

        public void UpdateTabs()
        {
#if DEBUG
            Plugin.Log.Info("Tabs updated");
#endif

            switch (CurrentTab)
            {
                case CategoryTab.Milestones:
                    _ = SetMilestones(_currentMilestoneTab);
                    break;
                case CategoryTab.Missions:
                    UpdateMissionTab();
                    break;
            }
        }

        public void StopTimer()
        {
            if (TimeUpdaterCanceller is null)
                return;

            if (_updateTimeRoutine is not null)
            {
                IEnumerator currentRoutine = _updateTimeRoutine;
                _mainThreadDispatcher.EnqueueStopRoutine(currentRoutine);
                _updateTimeRoutine = null;
            }

            TimeUpdaterCanceller.Cancel();
            TimeUpdaterCanceller.Dispose();
            TimeUpdaterCanceller = null;
        }

        public void UpdateTimer()
        {
            if (TimeUpdaterCanceller is not null)
            {
                TimeUpdaterCanceller.Cancel();
                TimeUpdaterCanceller.Dispose();
            }

            TimeUpdaterCanceller = new();

            CancellationToken ct = TimeUpdaterCanceller.Token;

            WaitForEndOfFrame WaitInstruction = new();
            WaitForSeconds DelayInstruction = new(1);

            IEnumerator UpdateTime()
            {

                yield return WaitInstruction;

                OnTimerUpdate?.Invoke();

                if (playerMission.DailyRefreshDate <= DateTime.UtcNow && OnDailyRefresh is not null)
                {
                    StopTimer();
                    UnityMainThreadTaskScheduler.Factory.StartNew(OnDailyRefresh.Invoke).ContinueWith(finish => UpdateTimer());
                }

                if (ct.IsCancellationRequested)
                    yield break;

                yield return DelayInstruction;
            }

            IEnumerator Clock()
            {
                while (!ct.IsCancellationRequested)
                    yield return UpdateTime();
            }

            if (_updateTimeRoutine is not null)
            {
                IEnumerator currentRoutine = _updateTimeRoutine;
                _mainThreadDispatcher.EnqueueStopRoutine(currentRoutine);
            }

            _updateTimeRoutine = Clock();

            _mainThreadDispatcher.EnqueueRoutine(_updateTimeRoutine);
        }

        private async Task SetMilestones(MilestoneTab tab)
        {
            AsyncLock.Releaser? locker = await milestoneLock.LockAsync();

            if (locker is null)
                return;

            using (locker.Value)
            {
                IsLoading = true;

                try
                {
                    _milestoneCells.Clear();
                    _milestonesList.Data().Clear();

                    _milestones = await accSaberStore.GetUserMilestones(tab == MilestoneTab.Completed);

                    foreach (AccSaberMilestone milestone in _milestones)
                    {
                        _milestoneCells.Add(new MilestoneCell(milestone));
                    }

                    _milestonesList.TableView().ReloadData();
                }
                catch (Exception e)
                {
                    Plugin.Log.Error("There was an error loading the milestones!\n" + e);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        internal class MilestoneCell : Utils.Safety.SafeNotifyPropertyChanged
        {
            public readonly AccSaberMilestone data;

            private readonly bool flip;
            private readonly float progressPercent;

            private readonly Color bgColor, rankColor;

            private float DisplayableProgress => progressPercent * 100f;

            private readonly float Prog, Targ;
            private bool _showStatus;

            public MilestoneCell(AccSaberMilestone milestoneData)
            {
                data = milestoneData;

                completed = data.Completed;
                notCompleted = !completed;
                _showStatus = false;

                flip = milestoneData.Completed ^ milestoneData.Progress > milestoneData.TargetValue;
                Prog = flip ? data.TargetValue : data.Progress;
                Targ = flip ? data.Progress : data.TargetValue;

                progressPercent = milestoneData.Completed ? 1f : AccSaberMilestone.CalcProgress(milestoneData.TargetValue, milestoneData.Progress, flip);

                rankColor = ColorUtils.GetMilestoneRankColor(data.Tier).Color();

                const float brightnessThreshold = 0.6f;

                Color c = rankColor;
                c.a = 0.35f;
                float maxColor = c.maxColorComponent;
                if (maxColor > brightnessThreshold)
                {
                    float curve = maxColor - brightnessThreshold;
                    c.r -= curve;
                    c.g -= curve;
                    c.b -= curve;
                }

                bgColor = c;

            }

            [UIValue(nameof(completed))] private readonly bool completed;
            [UIValue(nameof(notCompleted))] private readonly bool notCompleted;

            [UIValue(nameof(Progress))] public string Progress => $"<color={ColorUtils.GetMilestoneRankColor(data.Tier).DimColor(2)}>" + (DisplayableProgress >= 99.99f ? "99.99" : DisplayableProgress.ToString("N2")) + "%</color>";

            [UIValue(nameof(ExactProgress))]
            public string ExactProgress
            {
                get
                {
                    string middle;
                    if (data.TargetValue >= 1000)
                        middle = $"{Prog:N0} / {Targ:N0}";
                    else if (data.TargetValue < 1)
                        middle = $"{Prog * 100f:0.####}% / {Targ * 100f:0.####}%";
                    else
                        middle = $"{Prog:0.####} / {Targ:0.####}";

                    return $"<color={ColorUtils.GetMilestoneRankColor(data.Tier).DimColor(6)}>({middle})</color>";
                }
            }

            [UIValue(nameof(Tier))] public string Tier => $"<color={ColorUtils.GetMilestoneRankColor(data.Tier)}>{data.Tier.Capitialize()}</color>";
            [UIValue(nameof(Title))] public string Title => $"{data.Title}";
            [UIValue(nameof(Description))] public string Description => $"<color={ColorUtils.GREY}>{data.Description}</color>";

            [UIValue(nameof(ShowStatus))]
            public bool ShowStatus
            {
                get => _showStatus;
                set
                {
                    if (_showStatus == value)
                        return;

                    _showStatus = value;
                    NotifyPropertyChanged(nameof(ShowStatus));
                    NotifyPropertyChanged(nameof(NotShowStatus));
                }
            }

            [UIValue(nameof(NotShowStatus))] public bool NotShowStatus => !ShowStatus;

            [UIComponent(nameof(PercentBarTop))] private readonly LayoutElement PercentBarTop = null!;
            [UIComponent(nameof(PercentBarTop))] private readonly ImageView PercentBarTop_image = null!;
            [UIComponent(nameof(PercentBarBottom))] private readonly LayoutElement PercentBarBottom = null!;
            [UIComponent(nameof(PercentBarBottom))] private readonly ImageView PercentBarBottom_image = null!;

            [UIComponent(nameof(cellContainer))] private readonly CustomBackground cellContainer = null!;

            [UIComponent(nameof(StatusText))] private readonly TextMeshProUGUI StatusText = null!;

            [UIValue(nameof(oneXonePic))] public const string oneXonePic = ResourcePaths.PIXEL;
            [UIValue(nameof(bgPath))] public const string bgPath = ResourcePaths.CELL_PIXEL;

            [UIValue(nameof(greenColor))] public const string greenColor = ColorUtils.LEVEL_DIM;

            [UIValue(nameof(listWidth))] public const float listWidth = 100f;
            [UIValue(nameof(cellSize))] public const float cellSize = 13.5f;
            [UIValue(nameof(FontSize))] public const float FontSize = 3f;
            [UIValue(nameof(barSpacer))] public const float barSpacer = 5f;
            [UIValue(nameof(progLen))] public const float progLen = 10f;
            [UIValue(nameof(exactProgLen))] public const float exactProgLen = 25f;
            [UIValue(nameof(barLen))] public const float barLen = listWidth - barSpacer - progLen - exactProgLen;

            [UIAction("#post-parse")]
            private void PostParse()
            {
                PercentBarTop.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * progressPercent);
                PercentBarBottom.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * (1 - progressPercent));

                PercentBarTop_image.color = rankColor;
                PercentBarBottom_image.color = ColorUtils.TECH.Color();

                cellContainer.Background?.color = bgColor;
            }

            internal void UpdateStatus(string? text)
            {
                ShowStatus = text is not null;

                if (ShowStatus)
                    StatusText.SetText(text);
            }
        }
    }
}
