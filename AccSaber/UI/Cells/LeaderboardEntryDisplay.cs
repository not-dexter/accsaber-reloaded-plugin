using System;
using System.ComponentModel;
using System.Linq;
using AccSaber.Configuration;
using AccSaber.Consts;
using AccSaber.Models;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using AccsaberLeaderboard.UI.Components;
using BeatSaberMarkupLanguage.Attributes;
using UnityEngine;
using Zenject;
using static AccSaber.UI.ViewControllers.AccSaberLeaderboardViewController;
using static AccSaber.Utils.ColorUtils;

namespace AccSaber.UI.Cells
{
    internal class LeaderboardEntryDisplay : ICellDataSource, INotifyPropertyChanged
    {
        public string TemplatePath => ResourcePaths.LEADERBOARD_CELL;
        public float CellSize => Parent.OnPlayerPage ? BIG_CELL_SIZE : SMALL_CELL_SIZE;
        public int TemplateId { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public Coroutine? UnderlineFadeRoutine { get; set; }
        public Coroutine? BackgroundFadeRoutine { get; set; }

        public readonly AccSaberLeaderboardEntry ScoreData;
        private readonly AccSaberLeaderboardViewController Parent;
        private readonly PlayerSocialLife PlayerInfo;
        private readonly PluginConfig Config;

        internal LeaderboardEntryDisplay(AccSaberLeaderboardEntry data, AccSaberLeaderboardViewController parent, PlayerSocialLife playerInfo, PluginConfig config)
        {
            ScoreData = data;
            Parent = parent;
            PlayerInfo = playerInfo;
            Config = config;
        }

        [UIComponent(nameof(Container))] public readonly CustomBackground Container = null!;

        [UIValue(nameof(Score))] public string Score => $"<color={GREY}>{ScoreData.Score:N0}</color>";

        [UIValue(nameof(PlayerName))] public string PlayerName => ScoreData.PlayerName;

        [UIValue(nameof(Rank))] public string Rank => $"<color={RANK}>#{ScoreData.Rank}</color>";

        [UIValue(nameof(AP))] public string AP => $"<color={ColorUtils.AP}>{ScoreData.AP:N2}ap</color>";

        [UIValue(nameof(Acc))] public string Acc => $"<color={ACC}>{(ScoreData.Accuracy * 100f).ToString($"N{Parent.AccDecimals}")}%</color>";

        [UIValue(nameof(TimeSet))] public string TimeSet => $"<color={GetTimeSetColor()}><size=80%>{ScoreData.TimeSet.ToRelativeTime(1)[..^1]}</size></color>";

        [UIValue(nameof(BGColor))]
        public string BGColor
        {
            get
            {
                if (ScoreData.PlayerId.Equals(PlayerInfo.PlayerID))
                    return HIGHLIGHT;

                if (Parent.DisplayType != LeaderboardDisplayType.Relations)
                    return Parent.MissionTargets.Contains((ScoreData.PlayerId, ScoreData.DifficultyId)) ? RELATIONS_TARGETED : DIMMER;

                if (PlayerInfo.PlayerRivalIDs_Internal.Contains(ScoreData.PlayerId))
                    return RELATIONS_TARGETED;
                return RELATIONS_ACC;
            }
        }

        [UIValue(nameof(AllowUnderline))] public bool AllowUnderline => Parent.OnPlayerPage || !ScoreData.PlayerId.Equals(PlayerInfo.PlayerID);

        [UIValue(nameof(Mistakes))] public string Mistakes => $"<color=#ef4444>{ScoreData.Misses + (ScoreData.BombHits ?? 0) + ScoreData.BadCuts + (ScoreData.WallHits ?? 0)}x</color>";

        [UIValue(nameof(FullCombo))] public bool FullCombo => ScoreData.FC;
        [UIValue(nameof(NotFullCombo))] public bool NotFullCombo => !FullCombo;
        [UIValue(nameof(ShowCombo))] public bool ShowCombo => Parent.ShowCombo;

        [UIValue(nameof(Streak))] public string Streak => $"<color={GREY}>{ScoreData.Streak115 ?? -1:N0}x</color> <color={GREY_DIM}>115</color>";
        [UIValue(nameof(ShowStreak))] public bool ShowStreak => Parent.ShowStreak;

        [UIValue(nameof(Pixelimg))] private const string Pixelimg = ResourcePaths.PIXEL;

        [UIValue(nameof(FontSize))] public float FontSize => Parent.OnPlayerPage ? BIG_FONT_SIZE : SMALL_FONT_SIZE;
        [UIValue(nameof(TimeSize))] public float TimeSize => FontSize - 0.5f;
        [UIValue(nameof(ContainerHeight))] public float ContainerHeight => (Parent.OnPlayerPage ? BIG_CELL_SIZE : SMALL_CELL_SIZE) - 0.1f;

        [UIValue(nameof(parentContainerWidth))] public const float parentContainerWidth = containerWidth;
        [UIValue(nameof(containerPadding))] public const int containerPadding = 1;
        [UIValue(nameof(elementSpacing))] public const float elementSpacing = 0f;

        [UIValue(nameof(rankWidth))] public const float rankWidth = 10f;
        [UIValue(nameof(apWidth))] public const float apWidth = 12f + apPadding;
        [UIValue(nameof(apPadding))] public const int apPadding = 2;
        [UIValue(nameof(accWidth))] public const float accWidth = 12f;
        [UIValue(nameof(scoreWidth))] public const float scoreWidth = 8f + scorePadding;
        [UIValue(nameof(scorePadding))] public const int scorePadding = 2;
        [UIValue(nameof(timeSetWidth))] public const float timeSetWidth = 12f;
        [UIValue(nameof(comboWidth))] public const float comboWidth = 2.5f + comboPadding;
        [UIValue(nameof(comboPadding))] public const int comboPadding = 1;
        [UIValue(nameof(streakWidth))] public const float streakWidth = 8f;

        [UIValue("nameWidth")]
        public float NameWidth
        {
            get
            {
                bool hasCombo = ShowCombo, hasStreak = ShowStreak;
                float spacingNum = 5f;
                float subtractNum = containerWidth - rankWidth - apWidth - accWidth - scoreWidth - timeSetWidth - (containerPadding * 2f);

                if (hasCombo)
                {
                    ++spacingNum;
                    subtractNum -= comboWidth;
                }

                if (hasStreak)
                {
                    ++subtractNum;
                    subtractNum -= streakWidth;
                }

                return subtractNum - (elementSpacing * spacingNum);
            }
        }

        public const string DefaultUnderlineColor = "#AAA6";

        public Color UnderlineColor
        {
            get => Container.Underline!.color;
            set => Container.Underline!.color = value;
        }

        public Color BackgroundColor
        {
            get => Container.Background!.color;
            set => Container.Background!.color = value;
        }

        private static readonly int[] TimeSetPointList = [MiscUtils.SECONDS_WEEK * 2, MiscUtils.SECONDS_YEAR / 2, MiscUtils.SECONDS_YEAR, MiscUtils.SECONDS_YEAR * 2];
        private static readonly float[] TimeSetStepSizes = [0.25f, 0.35f, 0.25f, 0.15f];

        private string GetTimeSetColor()
        {
            const string upperColor = GREY_DIM;

            float seconds = (float)(DateTime.UtcNow - ScoreData.TimeSet.ToUniversalTime()).TotalSeconds;

            int i = 0;
            float stepOffset = 0f;

            for (; i < TimeSetPointList.Length && seconds > TimeSetPointList[i]; ++i)
                stepOffset += TimeSetStepSizes[i];

            if (i == TimeSetPointList.Length)
                return upperColor;

            int offset = i == 0 ? 0 : TimeSetPointList[i - 1];
            float percent = (seconds - offset) / ((TimeSetPointList[i] - offset) * TimeSetPointList.Length);

            return Color.Lerp(Color.white, upperColor.Color(), stepOffset + percent).Color();
        }

        [UIAction("#post-parse")]
        private void PostParse()
        {
            Container.Underline?.color = DefaultUnderlineColor.Color();

            Config.PropertyChanged += OnSettingsUpdate;
        }

        private void OnSettingsUpdate(object sender, PropertyChangedEventArgs args)
        {
            if (!(Container?.gameObject?.activeInHierarchy ?? false))
                return;

            switch (args?.PropertyName)
            {
                case nameof(PluginConfig.ShowCombo):
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowCombo)));
                    break;
                case nameof(PluginConfig.ShowStreak):
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ShowStreak)));
                    break;
                case nameof(PluginConfig.AccDecimals):
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Acc)));
                    break;
                default:
                    Plugin.Log.Critical("Unhandled property changed in AccSaberLeaderboardEntry: " + args?.PropertyName);
                    return;
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(NameWidth)));
        }

        ~LeaderboardEntryDisplay()
        {
            Config.PropertyChanged -= OnSettingsUpdate;
        }

        internal sealed class Factory : PlaceholderFactory<AccSaberLeaderboardEntry, LeaderboardEntryDisplay>;
    }
}
