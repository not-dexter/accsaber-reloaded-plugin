using AccSaber.Consts;
using AccSaber.Models;
using AccSaber.Utils;
using AccSaber.Utils.Misc.Interfaces;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using HMUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AccSaber.UI.MenuButton.ViewControllers.Objectives.Missions
{
    internal class AccSaberMissionCell(AccSaberMission data, AccSaberBasicDifficulty? targetDiff) : SafeNotifyPropertyChanged, ICellDataSource, IMissionCell
    {
        public string TemplatePath => ResourcePaths.ACC_SABER_MISSION_CELL;

        public float CellSize => 15;

        public int TemplateId { get; set; }

        public AccSaberMission Data { get; } = data;

        public readonly AccSaberBasicDifficulty? TargetDiff = targetDiff;

        private bool _showStatus = false;
        private string _statusText = null!;

        private readonly string color = data.Band switch
        {
            Utils.MissionBand.extreme => "#ffd700",
            Utils.MissionBand.hard => "#f97316",
            Utils.MissionBand.medium => "#3cb371",
            Utils.MissionBand.motd => "#aa33bb",
            _ => ColorUtils.GREY
        };

        [UIValue("showProgress")]
        public bool ShowProgress = (data.TargetCount is not null || data.TargetXp is not null) && !data.Completed;

        [UIValue("showStatus")]
        public bool ShowStatus
        {
            get => _showStatus;
            set
            {
                bool update = value ^ _showStatus;
                _showStatus = value;

                if (update)
                {
                    NotifyPropertyChanged(nameof(ShowStatus));
                    NotifyPropertyChanged(nameof(NotShowStatus));
                }
            }
        }

        [UIValue("notShowStatus")]
        public bool NotShowStatus => !ShowStatus;

        [UIValue("statusText")]
        public string StatusText
        {
            get => _statusText;
            set
            {
#if NEW_VERSION
                _statusText = value;
#else
                    _statusText = $"<size=20%>{value}</size>";
#endif
                NotifyPropertyChanged(nameof(StatusText));
            }
        }

        [UIValue("target")]
        public string Target = $"{data.ProgressCount}/{data.TargetCount}";

        [UIValue("mission")] public string Mission = $"{data.Name} <size=80%><color={ColorUtils.GetColor(data.Category)}>{data.Category.ToString().ToUpper()}</color></size>";

        private readonly string Band = data.Pool switch
        {
            "community" => $"<color={ColorUtils.TRUE}>Community</color>",
            _ => string.Empty
        };

        [UIValue("missionBand")] public string MissionBand => (Data.MissionPool is MissionPool.Community or MissionPool.Event) ? Band : $"<color={color}>{Data.Band.ToString().ToUpper()}</color>";

        [UIValue("description")] public string Description => $"<color={ColorUtils.GREY}>{DescriptionParser()}</color>";

        private string DescriptionParser()
        {
            if (TargetDiff is null)
                return Data.Description;
            else
                return Data.Description.Replace(EnumUtils.DiffToReloadedDiff(TargetDiff.Difficulty).ToString(), TargetDiff.Difficulty.ToString());
        }

        [UIValue("extraText")]
        public string ExtraText = data.ExtraText is not null ? $"<color={ColorUtils.GREY}>{data.ExtraText}</color>" : data.Type switch
        {
            MissionType.SNIPE_PLAYER_ON_MAP => $"<color={ColorUtils.GREY}>(Get <color={ColorUtils.AP}>{data.TargetAp:N2}ap</color> or <color={ColorUtils.GetColor(data.Category)}>{data.TargetAcc:N2}%</color>)</color>",
            _ => string.Empty,
        };

        [UIValue("showExtraText")] public bool ShowExtraText => ExtraText.Length > 0;

        [UIValue("missionXP")]
        public string MissionXP =
            $"<color={ColorUtils.AP}>+{data.XpReward} XP" +
            (data.Band is Utils.MissionBand.motd ? "+" : string.Empty) +
            "</color>" +
            (data.ItemReward is null ? string.Empty : $" <color=#888>|</color> <size=75%><color={ColorUtils.RANK}>1x {data.ItemReward.Name}</color>");

        [UIValue("exactProgress")]
        public string ExactProgress =>
            ShowProgress ?
            $"<color={ColorUtils.GREY}>({Data.ProgressCount} / {Data.TargetCount ?? Data.TargetXp}{(Data.TargetXp is null ? string.Empty : " XP")})</color>" :
            string.Empty;

        [UIValue(nameof(completed))] private readonly bool completed = data.Completed;

        [UIValue(nameof(targetExists))] private readonly bool targetExists = (data.TargetCount is not null || data.TargetXp is not null) && !data.Completed;

        [UIValue(nameof(oneXonePic))] public const string oneXonePic = ResourcePaths.PIXEL;

        [UIObject(nameof(backgroundContainer))] private readonly GameObject backgroundContainer = null!;

        [UIComponent(nameof(PercentBarTop))] private readonly LayoutElement PercentBarTop = null!;
        [UIComponent(nameof(PercentBarTop))] private readonly ImageView PercentBarTop_image = null!;
        [UIComponent(nameof(PercentBarBottom))] private readonly LayoutElement PercentBarBottom = null!;
        [UIComponent(nameof(PercentBarBottom))] private readonly ImageView PercentBarBottom_image = null!;
        [UIComponent(nameof(DescriptionText))] private readonly TextMeshProUGUI DescriptionText = null!;

        [UIValue(nameof(listWidth))] public const float listWidth = 60f;
        [UIValue(nameof(barSpacer))] public const float barSpacer = 0f;
        [UIValue(nameof(exactProgLen))] public const float exactProgLen = 13f;
        [UIValue(nameof(barLen))] public const float barLen = listWidth - barSpacer - exactProgLen;

        [UIAction("#post-parse")]
        private void PostParse()
        {
            float progress = Progress();

            PercentBarTop?.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * progress);
            PercentBarBottom?.transform.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, barLen * (1 - progress));

            PercentBarTop_image?.color = ColorUtils.GetColor(Data.Category ?? APCategory.Overall).Color();
            PercentBarBottom_image?.color = ColorUtils.GREY.Color().ColorWithAlpha(0.15f);

            DescriptionText.enableAutoSizing = true;
            DescriptionText.fontSizeMin = 2f;
            DescriptionText.fontSizeMax = 2.5f;

            string color = Data.Band is not null and Utils.MissionBand.motd ? "#c07" : ColorUtils.GetColorDim(Data.Category ?? APCategory.Overall);

            Backgroundable bg = backgroundContainer.GetComponentInChildren<Backgroundable>();
            bg.ApplyColor(color.Color());
            bg.ApplyAlpha(0.15f);
        }

        private float Progress()
        {
            float progress = Data.ProgressCount;
            int target = 0;

            switch (Data.Type)
            {
                case MissionType.XP_IN_WINDOW:
                    target = Data.TargetXp!.Value; break;
                default:
                    if (Data.TargetCount is not null)
                        target = Data.TargetCount!.Value; break;
            }

            if (target > 0)
            {
                if (progress > 0)
                    return progress / target;
                else
                    return 0.01f / target;
            }

            return 0f;
        }

        public void UpdateStatus(string? text)
        {
            bool update = text is not null;
            ShowStatus = update;

            if (update)
                StatusText = text!;
        }
    }
}
