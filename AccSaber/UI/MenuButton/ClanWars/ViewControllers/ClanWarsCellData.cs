using System;
using System.ComponentModel;
using AccSaber.Consts;
using AccSaber.Models.WarModels;
using AccSaber.Utils;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers
{
    internal class WarCellData(AccSaberClanWar war) : ICellDataSource, INotifyPropertyChanged
    {
        public string TemplatePath { get; } = ResourcePaths.CLAN_WARS_WAR_CELL;
        public float CellSize { get; } = 10f;
        public int TemplateId { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public readonly AccSaberClanWar War = war;

        [UIValue(nameof(WarName))]
        public string WarName => $"War #{War.Id.ToString()[..8]}";

        [UIValue(nameof(WarStatus))]
        public string WarStatus => "Active";

        [UIValue(nameof(DefendingClan))]
        public string DefendingClan => War.DefendingClanData?.LeadClan?.Name ?? "Unknown";

        [UIValue(nameof(AttackingClan))]
        public string AttackingClan => War.AttackingClanData?.LeadClan?.Name ?? "Unknown";
    }

    internal class PlayerHealthCellData(string playerName, float health) : Utils.Safety.SafeNotifyPropertyChanged, ICellDataSource
    {
        public string TemplatePath { get; } = ResourcePaths.CLAN_WARS_PLAYER_HEALTH_CELL;
        public float CellSize { get; } = 5f;
        public int TemplateId { get; set; }

        [UIValue(nameof(PlayerName))]
        public string PlayerName => playerName.ClampString(16);

        [UIValue(nameof(Health))]
        public string Health => $"{health:F1}";
    }

    internal class WarMapCellData(string mapName, Guid diffId, float complexity, APCategory? category, float? playerPercent) : Utils.Safety.SafeNotifyPropertyChanged
    {
        public readonly Guid DiffId = diffId;

        [UIValue(nameof(MapName))]
        public readonly string MapName = mapName;

        [UIValue(nameof(MapComplexity))]
        public readonly string MapComplexity = $"<color={ColorUtils.RANK}>{complexity:F2} " + ResourcePaths.Star + "</color>";

        [UIValue(nameof(MapCategory))]
        public readonly string MapCategory = category?.ToString() is string s ? $"<color={category.ToColor()}>{s}</color>" : "Unknown";

        [UIValue(nameof(PlayerPB))]
        public readonly string PlayerPB = playerPercent is null ? "<color=red>No Score.</color>" : $"<color={ColorUtils.ACC}>{playerPercent.Value * 100f:F2}%</color>";
    }
}
