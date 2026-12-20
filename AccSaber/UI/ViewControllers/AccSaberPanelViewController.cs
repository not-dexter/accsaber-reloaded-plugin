using System;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Configuration;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.Models.PlayerModels;
using AccSaber.UI.MenuButton;
using AccSaber.UI.MenuButton.Campaigns;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using HMUI;
using SiraUtil.Logging;
using Tweening;
using UnityEngine;
using Zenject;

namespace AccSaber.UI.ViewControllers
{
    [ViewDefinition("AccSaber.UI.Views.AccSaberPanelView.bsml")]
    [HotReload(RelativePathToLayout = @"..\UI\Views\AccSaberPanelView.bsml")]
    internal sealed class AccSaberPanelViewController : BSMLSafeAutomaticViewController, IInitializable, IDisposable
    {
        [UIComponent("container")] private readonly Backgroundable _container = null!;
        [UIComponent("logo")] private ImageView _logo = null!;
        [UIComponent("logo")]
        private readonly ClickableImage _logoClickable = null!;
        [UIComponent("separator")] private ImageView _separator = null!;

        private bool _parsed;
        private bool _firstMap = true;
        private bool _loadingActive;
        private string _promptText = string.Empty;

        public bool LogoDoesTransition { get; set; } = true;

        private SiraLog _log = null!;
        private PluginConfig _pluginConfig = null!;
        private AccSaberStore _accSaberStore = null!;
        private CategoryUtils _categoryUtils = null!;
        private TimeTweeningManager _timeTweeningManager = null!;
        private AccSaberMainFlowCoordinator _mainFlowCoordinator = null!;
        private AccSaberCampaignFlow _campaignFlowCoordinator = null!;
        private AccsaberAPI _api = null!;
        private Throttler _throttler = null!;

        public event Action? OnSettingsClicked, OnLogoClicked;

        [Inject]
        public void Construct(SiraLog siraLog, PluginConfig pluginConfig, AccSaberStore accSaberStore, CategoryUtils categoryUtils, TimeTweeningManager timeTweeningManager, AccSaberMainFlowCoordinator accSaberMainFlowCoordinator, AccsaberAPI api, Throttler throttler, AccSaberCampaignFlow accSaberCampaignFlow)
        {
            _log = siraLog;
            _pluginConfig = pluginConfig;
            _accSaberStore = accSaberStore;
            _categoryUtils = categoryUtils;
            _timeTweeningManager = timeTweeningManager;
            _mainFlowCoordinator = accSaberMainFlowCoordinator;
            _campaignFlowCoordinator = accSaberCampaignFlow;
            _api = api;
            _throttler = throttler;
        }

        private void AccSaberStoreOnOnAccSaberRankedMapUpdated(AccSaberBasicDifficulty? mapInfo)
        {
            void Update()
            {
                if (_api.CurrentLoginState == AccsaberAPI.LoginState.Success && !_firstMap)
                    PromptText = string.Empty;

                _firstMap = false;

                if (mapInfo is null || !_parsed)
                {
                    return;
                }

                NotifyPropertyChanged(nameof(OverallRankingText));
                NotifyPropertyChanged(nameof(CategoryRankingText));
                NotifyPropertyChanged(nameof(MapComplexityText));

                if (_pluginConfig.RainbowHeader)
                {
                    return;
                }

                string category = mapInfo is AccSaberDifficulty diff && diff.Status != MapStatus.Ranked ? diff.RankedStatus : mapInfo.Category?.ToString() ?? string.Empty;

                if (!_container.gameObject.activeInHierarchy)
                {
                    SetBannerColor(category);
                }
                else
                {
                    TweenBannerColor(category);
                }
            }

            _mainThreadDispatcher.EnqueueAction(Update);
        }

        private void AccSaberStoreOnOnUpdatingFromAccSaberAPI() => _mainThreadDispatcher.EnqueueAction(() => LoadingActive = true);

        private void AccSaberStoreOnOnUpdatedFromAccSaberAPI(bool isNew)
        {
            void Update()
            {
                if (isNew)
                {
                    NotifyPropertyChanged(nameof(OverallRankingText));
                    NotifyPropertyChanged(nameof(CategoryRankingText));
                }

                LoadingActive = false;
            }

            _mainThreadDispatcher.EnqueueAction(Update);
        }

        private void AccSaberAPIOnOnLoginUpdated(AccsaberAPI.LoginState loginState, string content)
        {
            void Update()
            {
                LoadingActive = loginState == AccsaberAPI.LoginState.InProgress;

                string _color = loginState switch
                {
                    AccsaberAPI.LoginState.InProgress => ColorUtils.GREY,
                    AccsaberAPI.LoginState.Success => "#00FF00",
                    AccsaberAPI.LoginState.Failed => ColorUtils.TECH,
                    _ => string.Empty
                };

                PromptText = $"<color={_color}>{content}</color>";
            }

            _mainThreadDispatcher.EnqueueAction(Update);
        }

        public void Initialize()
        {
            _accSaberStore.OnAccSaberRankedMapUpdated += AccSaberStoreOnOnAccSaberRankedMapUpdated;
            _accSaberStore.OnUpdatingFromAccSaberAPI += AccSaberStoreOnOnUpdatingFromAccSaberAPI;
            _accSaberStore.OnUpdatedFromAccSaberAPI += AccSaberStoreOnOnUpdatedFromAccSaberAPI;
            _api.OnLoginUpdated += AccSaberAPIOnOnLoginUpdated;
        }

        public void Dispose()
        {
            _accSaberStore.OnAccSaberRankedMapUpdated -= AccSaberStoreOnOnAccSaberRankedMapUpdated;
            _accSaberStore.OnUpdatingFromAccSaberAPI -= AccSaberStoreOnOnUpdatingFromAccSaberAPI;
            _accSaberStore.OnUpdatedFromAccSaberAPI -= AccSaberStoreOnOnUpdatedFromAccSaberAPI;
            _api.OnLoginUpdated -= AccSaberAPIOnOnLoginUpdated;
        }

        public override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            base.DidActivate(firstActivation, addedToHierarchy, screenSystemEnabling);

            if (firstActivation || !_parsed)
                return;

            if (_pluginConfig.RainbowHeader)
            {
                _ = ToggleRainbowBannerTween(true);
            }
        }

        public override void DidDeactivate(bool removedFromHierarchy, bool screenSystemDisabling)
        {
            base.DidDeactivate(removedFromHierarchy, screenSystemDisabling);

            _timeTweeningManager.KillAllTweens(this);
        }

        private void SetBannerColor(string category)
        {
            if (_container.Background() is not ImageView background || _pluginConfig.RainbowHeader)
            {
                return;
            }

            Color color = GetCategoryColor(category);
            background.color0 = color;
            background.color1 = color.ColorWithAlpha(0);
        }

        private void TweenBannerColor(string category)
        {
            if (_container.Background() is not ImageView background)
            {
                return;
            }

            _timeTweeningManager.KillAllTweens(this);

            Color originalColor = background.color0;
            Color targetColor = GetCategoryColor(category);

            ColorTween firstTween = new(originalColor, targetColor, val => background.color0 = val, 0.25f, EaseType.InSine);
            ColorTween secondTween = new(originalColor, targetColor, val => background.color1 = val.ColorWithAlpha(0), 0.25f, EaseType.InSine, 0.15f);

            _timeTweeningManager.AddTween(firstTween, this);
            _timeTweeningManager.AddTween(secondTween, this);
        }

        private async Task ToggleRainbowBannerTween(bool enable)
        {
            MainThreadDispatcher.AssertOnMainThread();

            if (_container.Background() is not ImageView background)
            {
                return;
            }

            if (enable)
            {
                FloatTween tween = new(0f, 1, val => background.color0 = Color.HSVToRGB((val + 0.2f) % 1f, 1f, 1f), 6f, EaseType.Linear)
                {
                    loop = true
                };
                FloatTween tween2 = new(0f, 1, val => background.color1 = Color.HSVToRGB(val, 1f, 1f).ColorWithAlpha(0), 6f, EaseType.Linear)
                {
                    loop = true
                };

                _timeTweeningManager.AddTween(tween, this);
                await Task.Delay(100);
                if (tween.isKilled)
                {
                    return;
                }

                _timeTweeningManager.AddTween(tween2, this);
            }
            else
            {
                _timeTweeningManager.KillAllTweens(this);
                if (_accSaberStore.CurrentRankedMap?.Category is not null)
                {
                    AccSaberBasicDifficulty mapInfo = _accSaberStore.CurrentRankedMap;
                    SetBannerColor(mapInfo is AccSaberDifficulty diff && diff.Status != MapStatus.Ranked ? diff.RankedStatus : mapInfo.Category.ToString());
                }
            }
        }

        private Color GetCategoryColor(string category)
        {
            return category switch
            {
                "True" => new Color(0.015f, 0.906f, 0.176f, 1),
                "Standard" => new Color(0.039f, 0.573f, 0.918f, 1),
                "Tech" => new Color(0.902f, 0.027f, 0.027f, 1),
                "QUALIFIED" => new Color(1f, 1f, 0f, 1),
                "QUEUE" => new Color(1f, 1f, 0f, 1),
                _ => Color.gray
            };
        }

        [UIAction("#post-parse")]
        public void PostParse()
        {
            MainThreadDispatcher.AssertOnMainThread();

            if (_container.Background() is ImageView background)
            {
                background.material = Utilities.ImageResources.NoGlowMat;
                background.color = Color.gray;

                Accessors.GradientAccessor(ref background) = true;
                Accessors.SkewAccessor(ref background) = 0.18f;
            }

            Accessors.SkewAccessor(ref _logo) = 0.18f;
            _logo.SetVerticesDirty();

            Accessors.SkewAccessor(ref _separator) = 0.18f;
            _separator.SetVerticesDirty();

            _parsed = true;

            if (_accSaberStore.CurrentRankedMap is not null)
            {
                if (_pluginConfig.RainbowHeader)
                {
                    _ = ToggleRainbowBannerTween(true);
                    return;
                }

                AccSaberBasicDifficulty mapInfo = _accSaberStore.CurrentRankedMap;
                SetBannerColor(mapInfo is AccSaberDifficulty diff && diff.Status != MapStatus.Ranked ? diff.RankedStatus : mapInfo.Category?.ToString() ?? string.Empty);
            }
        }

        [UIAction("logo-clicked")]
        public void LogoClicked()
        {
            bool logoDoesTransition = LogoDoesTransition;

            OnLogoClicked?.Invoke();

            if (!_logoClickable || !logoDoesTransition)
                return;

            _mainFlowCoordinator.PresentFlowCoordinatorSafe();
        }

        [UIAction("settings-clicked")]
        public void SettingsClicked() => OnSettingsClicked!.Invoke();

        [UIValue("loading-active")]
        public bool LoadingActive
        {
            get => _loadingActive;
            set
            {
                _loadingActive = value;
                NotifyPropertyChanged();
            }
        }

        [UIValue("prompt-text")]
        public string PromptText
        {
            get => _promptText;
            set
            {
                _promptText = value;
                NotifyPropertyChanged();
            }
        }

        [UIValue("overall-ranking-text")]
        private string OverallRankingText
        {
            get
            {
                Guid overallId = _categoryUtils.CategoryToReloadedCategoryId(APCategory.Overall);
                AccSaberPlayerStats? currentOverallUser = _accSaberStore.CurrentUser?.Statistics?.FirstOrDefault(stat => stat.CategoryId == overallId);

                if (_accSaberStore.CurrentRankedMap is not AccSaberDifficulty diff || diff.Status == MapStatus.Ranked)
                    return $"<color=#EDFF55>  Ranking:</color> #{currentOverallUser?.Rank} <size=75%>(<color={ColorUtils.GetColor(_accSaberStore.CurrentRankedMap?.Category)}>{currentOverallUser?.AP:N2} AP</color>)";
                return $"<color=#EDFF55>Status:</color> {diff.RankedStatus}";
            }
        }

        [UIValue("category-ranking-text")]
        private string CategoryRankingText
        {
            get
            {
                Guid categoryId = _categoryUtils.CategoryToReloadedCategoryId(_accSaberStore.CurrentRankedMap?.Category ?? APCategory.Overall);
                AccSaberPlayerStats? currentCategoryUser = _accSaberStore.CurrentUser?.Statistics?.FirstOrDefault(stat => stat.CategoryId == categoryId);

                if (_accSaberStore.CurrentRankedMap is not AccSaberDifficulty diff || diff.Status == MapStatus.Ranked)
                    return $"<color=#EDFF55> Category Ranking:</color> #{currentCategoryUser?.Rank} <size=75%>(<color={ColorUtils.GetColor(_accSaberStore.CurrentRankedMap?.Category)}>{currentCategoryUser?.AP:N2} AP</color>)";
                return $"<color=#EDFF55>Criteria:</color> {diff.CriteriaStatus}";
            }
        }

        [UIValue("map-complexity-text")]
        private string MapComplexityText => _accSaberStore.CurrentRankedMap is not AccSaberDifficulty diff || diff.Status == MapStatus.Ranked ?
            $"<color=#EDFF55>Map Complexity:</color> {_accSaberStore.CurrentRankedMap?.Complexity ?? -1f:0.##}" :
            $"<color=#EDFF55>Category:</color> {_categoryUtils.ReloadedCategoryIdToCategory(diff.CategoryId)}";
    }
}
