// TODO: Add ACC Campaign badges when the API properly exposes the information

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Consts;
using AccSaber.Models.PlayerModels;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Parser;
using HMUI;
using TMPro;
using Tweening;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace AccSaber.UI.ViewControllers
{
    internal sealed class LeaderboardUserModalController : SafeNotifyPropertyChanged, IDisposable
    {
        private string? _userId;
        private AccSaberPlayer? _user;
        private bool _parsed;
        private bool _firstLoad;
        private bool _isLoading;
        private bool _relationLoading;
        private APCategory _categoryValue = APCategory.Overall;
        private string _username = string.Empty;
        private string _rank = null!;
        private string _country = null!;
        private Coroutine? titleRoutine, borderRoutine;
        private string _level = null!;
        private string _ap = null!;
        private string _xp = null!;
        private string _plays = null!;
        private string _headset = null!;

        private CancellationTokenSource? tokenSource = null;

        [UIValue("pixelImg")]
        private const string PixelImg = ResourcePaths.PIXEL;

        [UIValue("followColor")]
        private const string FollowColor = ColorUtils.RELATIONS_ACC;

        [UIValue("rivalColor")]
        private const string RivalColor = ColorUtils.RELATIONS_TARGETED;

        [UIComponent("modal")]
        private ModalView _modalView = null!;

        [UIComponent("category-dropdown")]
        private readonly Transform _categoryDropdown = null!;

        [UIComponent("profile-image")]
        private readonly ImageView _profileImage = null!;

        [UIComponent("user-info")]
        private readonly Transform _userInfo = null!;

        [UIComponent("progress-bar")]
        private readonly LayoutElement _progressBar = null!;

        [UIComponent("progress-bar")]
        private readonly ImageView _progressBarImage = null!;

        [UIComponent("progress-bar-inverse")]
        private readonly LayoutElement _progressBarInverse = null!;

        [UIComponent("title-text")]
        private readonly TextMeshProUGUI _titleText = null!;

        [UIComponent("playerName")]
        private readonly TextMeshProUGUI _playerName = null!;

        [UIValue("dimColor")] public const string dimColor = ColorUtils.DARK_BLUE;

        [UIComponent("playerImageBackground")] private readonly ImageView _playerImageBackground = null!;
        [UIComponent("playerImageBorder")] private readonly ImageView _playerImageBorder = null!;

        [UIValue("playerImageSize")] public const float playerImageSize = 15f;
        public const float borderSize = 1.5f;
        [UIValue("playerImageBGSize")] public const float playerImageBGSize = borderSize + playerImageSize;

        [UIParams]
        private readonly BSMLParserParams _parserParams = null!;

        private CanvasGroup? _userInfoCanvasGroup;

        [Inject] private readonly TimeTweeningManager _timeTweeningManager = null!;
        [Inject] private readonly MainFlowCoordinator _mainFlowCoordinator = null!;
        [Inject] private readonly LevelUtils _levelUtils = null!;
        [Inject] private readonly PlayerSocialLife _playerData = null!;
        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = MiscConsts.ModId)] private readonly Throttler _throttler = null!;
        [Inject] private readonly AccsaberAPI _accApi = null!;

        #region UI Values

        [UIValue("is-loading")]
        private bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                NotifyPropertyChanged(nameof(IsLoading));
                NotifyPropertyChanged(nameof(IsNotLoading));
            }
        }

        [UIValue("is-not-loading")]
        private bool IsNotLoading => !_isLoading;

        [UIValue("category-value")]
        private string CategoryValue
        {
            get => _categoryValue.ToString();
            set
            {
                _categoryValue = MiscUtils.ParseEnumDefault(value, APCategory.Overall);
                NotifyPropertyChanged(nameof(CategoryValue));
                _ = UpdateUserInfo();
            }
        }

        [UIValue("category-choices")]
        private readonly List<object> _categoryChoices = [.. new APCategory[] { APCategory.Overall, APCategory.True, APCategory.Standard, APCategory.Tech }.Select(a => a.ToString())];

        [UIValue("username")]
        private string Username
        {
            get => _username;
            set
            {
                _username = value;
                NotifyPropertyChanged(nameof(Username));
            }
        }

        [UIValue("rank")]
        private string Rank
        {
            get => _rank;
            set
            {
                _rank = value;
                NotifyPropertyChanged(nameof(Rank));
            }
        }

        [UIValue("country")]
        private string Country
        {
            get => _country;
            set
            {
                _country = value;
                NotifyPropertyChanged(nameof(Country));
            }
        }

        [UIValue("level")]
        private string Level
        {
            get => _level;
            set
            {
                _level = value;
                NotifyPropertyChanged(nameof(Level));
            }
        }

        [UIValue("ap")]
        private string Ap
        {
            get => _ap;
            set
            {
                _ap = value;
                NotifyPropertyChanged(nameof(Ap));
            }
        }

        [UIValue("xp")]
        private string Xp
        {
            get => _xp;
            set
            {
                _xp = value;
                NotifyPropertyChanged(nameof(Xp));
            }
        }

        [UIValue("plays")]
        private string Plays
        {
            get => _plays;
            set
            {
                _plays = value;
                NotifyPropertyChanged(nameof(Plays));
            }
        }

        [UIValue("headset")]
        private string Headset
        {
            get => _headset;
            set
            {
                _headset = value;
                NotifyPropertyChanged(nameof(Headset));
            }
        }

        #endregion

        [UIComponent("add-friend")]
        private readonly Button _friendButton = null!;
        [UIComponent("add-rival")]
        private readonly Button _rivalButton = null!;
        // [UIComponent("add-friend-bg")]
        // private readonly CustomBackground _friendButtonBG = null!;
        // [UIComponent("add-rival-bg")]
        // private readonly CustomBackground _rivalButtonBG = null!;

        [UIComponent("generate-playlist")]
        private readonly Button _generatePlaylist = null!;

        [UIValue("relation-loading")]
        private bool RelationLoading
        {
            get => _relationLoading;
            set
            {
                _relationLoading = value;
                NotifyPropertyChanged(nameof(RelationLoading));
            }
        }

        [UIAction("format-category")]
        private string FormatCategory(string value)
        {
            if (value == "Overall")
            {
                return value;
            }

            return value + " Acc";
        }

        [UIAction("friend-clicked")]
        private async void FriendClicked()
        {
            if (_userId is null)
                return;

            await _playerData.LoadTask;

            if (_playerData.PlayerFollowedIDs_Internal.Contains(_userId))
            {
                await _playerData.RemoveId(_userId, LeaderboardDisplayType.Followed);
                _friendButton.GetComponentInChildren<TextMeshProUGUI>().SetText("Add Friend");
            }
            else
            {
                await _playerData.AddId(_userId, LeaderboardDisplayType.Followed);
                _friendButton.GetComponentInChildren<TextMeshProUGUI>().SetText("Remove Friend");
            }
        }

        [UIAction("rival-clicked")]
        private async void RivalClicked()
        {
            if (_userId is null)
                return;

            await _playerData.LoadTask;

            if (_playerData.PlayerRivalIDs_Internal.Contains(_userId))
            {
                await _playerData.RemoveId(_userId, LeaderboardDisplayType.Rivals);
                _rivalButton.GetComponentInChildren<TextMeshProUGUI>().SetText("Add Rival");
            }
            else
            {
                await _playerData.AddId(_userId, LeaderboardDisplayType.Rivals);
                _rivalButton.GetComponentInChildren<TextMeshProUGUI>().SetText("Remove Rival");
            }
        }

        [UIAction("generate-playlist-clicked")]
        private async void GeneratePlaylistClicked()
        {
            if (_userId is null)
                return;

            await _playerData.LoadTask;

            TextMeshProUGUI buttonTextObj = _generatePlaylist.GetComponentInChildren<TextMeshProUGUI>();

            string previousButtonText = buttonTextObj.text;
            void UpdateButtonText(string? buttonText) => buttonTextObj.SetText(buttonText ?? previousButtonText);

            void ExitMenu()
            {
                OnModalClosed();
                _modalView.Hide(false);
                _mainFlowCoordinator.DismissFlowCoordinator(_mainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf(), immediately: true);
            }

            await _levelUtils.LoadPlaylist(_playerData.PlayerID!, _userId, _categoryValue, ExitMenu, UpdateButtonText);
        }

        private void Parse(Transform parentTransform)
        {
            if (!_parsed)
            {
                VersionUtils.BSMLParser_Instance.Parse(Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.LEADERBOARD_USER_MODAL), parentTransform.gameObject, this);
                _modalView.name = "AccSaberLeaderboardUserModal";
                _modalView.blockerClickedEvent += OnModalClosed;

                CanvasGroup canvasGroup = _modalView.gameObject.AddComponent<CanvasGroup>();
                ModalView dropdownModalView = _categoryDropdown.Find("DropdownTableView").GetComponent<ModalView>();
                dropdownModalView.AttachTo(_modalView);

                _userInfoCanvasGroup = _userInfo.gameObject.AddComponent<CanvasGroup>();

                _profileImage.material = MiscConsts.BORDER_MATERIAL;
                _playerImageBackground.material = MiscConsts.BORDER_MATERIAL;
                _playerImageBorder.material = MiscConsts.BORDER_MATERIAL;
                // _friendButtonBG.background!.material = MiscConsts.BORDER_MATERIAL;
                // _rivalButtonBG.background!.material = MiscConsts.BORDER_MATERIAL;

                // _friendButton.HighlightColor = ColorUtils.RELOADED.Color();
                // _rivalButton.HighlightColor = ColorUtils.TARGETED.Color();

                _parsed = true;
            }

            _playerName.enableAutoSizing = true;
            _playerName.fontSizeMin = 1f;
            _playerName.fontSizeMax = 5f;

            _modalView.transform.SetParent(parentTransform.transform);
            Accessors.ViewValidAccessor(ref _modalView) = false;
        }

        public void ShowModal(Transform parentTransform, string userId)
        {
            MainThreadDispatcher.AssertOnMainThread();

            Parse(parentTransform);

            _userId = userId;
            _firstLoad = true;

            if (!userId.Equals(_user?.PlayerId))
                _user = null;

            if (_playerData.PlayerID != userId)
            {
                _friendButton.gameObject.SetActive(true);
                _rivalButton.gameObject.SetActive(true);
                _generatePlaylist.gameObject.SetActive(true);

                if (_playerData.PlayerFollowedIDs_Internal.Contains(userId))
                    _friendButton.gameObject.GetComponentInChildren<TextMeshProUGUI>().SetText("Remove Friend");
                else
                    _friendButton.gameObject.GetComponentInChildren<TextMeshProUGUI>().SetText("Add Friend");

                if (_playerData.PlayerRivalIDs_Internal.Contains(userId))
                    _rivalButton.gameObject.GetComponentInChildren<TextMeshProUGUI>().SetText("Remove Rival");
                else
                    _rivalButton.gameObject.GetComponentInChildren<TextMeshProUGUI>().SetText("Add Rival");
            }
            else
            {
                _friendButton.gameObject.SetActive(false);
                _rivalButton.gameObject.SetActive(false);
                _generatePlaylist.gameObject.SetActive(false);
            }

            CategoryValue = APCategory.Overall.ToString();

            _parserParams.EmitEvent("close-modal");
            _parserParams.EmitEvent("open-modal");
        }

        public void HideModal()
        {
            if (!_parsed)
            {
                return;
            }

            _parserParams.EmitEvent("close-modal");
            OnModalClosed();
        }

        private async Task UpdateUserInfo()
        {
            CancellationTokenSource tokenSource = new();
            this.tokenSource = tokenSource;

            CancellationToken ct = tokenSource.Token;

            try
            {
                if (_userId is null)
                {
                    return;
                }

                if (_user is null)
                {
                    IsLoading = true;
                    _user = await _accApi.GetPlayerInfo(_userId, true, false, ct);
                }

                if (_user is not null)
                    await SetUserInfo(_user, _user.Statistics.First(stat => stat.Category == _categoryValue), ct);
            }
            catch (TaskCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
            }
            finally
            {
                tokenSource.Dispose();
                if (this.tokenSource == tokenSource)
                    this.tokenSource = null; // check to make sure no race condition occurs
            }
        }

        private async Task SetUserInfo(AccSaberPlayer userInfo, AccSaberPlayerStats stats, CancellationToken ct = default) // ty person for the progress bar -- you're welcome :)
        {
            string _color = userInfo.LevelData.PlayerTitle.ToLower() switch
            {
                "newcomer" => "#6B7280",
                "apprentice" => "#3b82f6",
                "adept" => "#10b981",
                "skilled" => "#cd7f32",
                "expert" => "#c0c0d0",
                "master" => "#fbbf24",
                "grandmaster" => "#8b5cf6",
                "legend" => "#f97316",
                "transcendent" => "#22d3ee",
                "mythic" => "#ef4444",
                "ascendant" => "#22d3ee",
                _ => "#f472b6",
            };

            string StatDiff(float stat)
            {
                if (stat != 0)
                    return (stat < 0) ? $"<color=#ef4444><size=65%>▼{Math.Abs(stat):F2}</size></color>" : $"<color=#22c55e><size=65%>▲{Math.Abs(stat):F2}</size></color>";
                else
                    return string.Empty;
            }

            string StatDiffInt(int stat)
            {
                if (stat != 0)
                    return (stat < 0) ? $"<color=#ef4444><size=65%>▼{Math.Abs(stat)}</size></color>" : $"<color=#22c55e><size=65%>▲{Math.Abs(stat)}</size></color>";
                else
                    return string.Empty;
            }

            try
            {
                MainThreadDispatcher.AssertOnMainThread();

                if (stats.StatDiffs is null && !await stats.LoadStatDiff(_api, _throttler, ct))
                    return;

                // this stat diff positioning fix is so lazy LMAO

                Username = $"{userInfo.PlayerName}";
                Rank = stats.StatDiffs!.RankingDiff != 0 ? $"<color=#FFFFFF00><size=65%>▼{Math.Abs(stats.StatDiffs.RankingDiff * -1)}</size></color> #{stats.Rank} {StatDiffInt(stats.StatDiffs.RankingDiff * -1)}" : $"#{stats.Rank}";
                Country = stats.StatDiffs.CountryDiff != 0 ? $"<color=#FFFFFF00><size=65%>▼{Math.Abs(stats.StatDiffs.CountryDiff * -1)}</size></color> #{stats.CountryRank} {StatDiffInt(stats.StatDiffs.CountryDiff * -1)}" : $"#{stats.CountryRank}";
                Ap = stats.StatDiffs.ApDiff != 0 ? $"<color=#FFFFFF00><size=65%>▼{Math.Abs(stats.StatDiffs.ApDiff * -1):F2}</size></color> {stats.AP:N2} AP {StatDiff(stats.StatDiffs.ApDiff)}" : $"{stats.AP:N2} AP";
                Level = $"LVL {userInfo.LevelData.PlayerLevel}";
                Xp = $"{userInfo.LevelData.XPForCurrentLevel:N0} / {userInfo.LevelData.XPForNextLevel:N0} XP";
                Plays = $"{stats.Plays} ranked plays";
                Headset = userInfo.Headset ?? string.Empty;

                if (titleRoutine is not null)
                    _mainThreadDispatcher.StopCoroutine(titleRoutine);

                await userInfo.LoadItems(_api, _throttler);

                IEnumerator WaitThenUpdate()
                {
                    yield return new WaitUntil(_titleText.IsActive);
                    yield return new WaitForEndOfFrame();
                    titleRoutine = userInfo.Items!.Set(_mainThreadDispatcher, _titleText);
                }

                _mainThreadDispatcher.StartCoroutine(WaitThenUpdate());

                if (borderRoutine is not null)
                    _mainThreadDispatcher.StopCoroutine(borderRoutine);

                borderRoutine = userInfo.Items!.Set(_mainThreadDispatcher, _playerImageBorder, _progressBarImage);

                const float barLen = 20f;

                _progressBar.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * userInfo.LevelData.ProgressPercent / 100f);
                _progressBarInverse.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * (1 - (userInfo.LevelData.ProgressPercent / 100f)));

                if (_firstLoad)
                {
                    if (userInfo.AvatarUrl is not null)
                        await _profileImage.SetImageAsync(userInfo.AvatarUrl, false);

                    _firstLoad = false;
                }
                else
                {
                    if (_userInfoCanvasGroup is null)
                    {
                        return;
                    }

                    FloatTween tween = new(0f, 1f, val => _userInfoCanvasGroup.alpha = val, 0.5f, EaseType.OutSine);
                    _timeTweeningManager.AddTween(tween, this);
                }
            }
            catch (TaskCanceledException) when (ct.IsCancellationRequested) { }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void OnModalClosed()
        {
            _user = null;

            tokenSource?.Cancel();

            if (titleRoutine is not null)
            {
                _mainThreadDispatcher.EnqueueStopRoutine(titleRoutine);
                titleRoutine = null;
            }

            if (borderRoutine is not null)
            {
                _mainThreadDispatcher.EnqueueStopRoutine(borderRoutine);
                borderRoutine = null;
            }
        }

        public void Dispose() => _modalView?.blockerClickedEvent -= OnModalClosed;
    }
}
