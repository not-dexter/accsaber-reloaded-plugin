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

    internal class PlayerHealthCellData(string playerName, float health) : ICellDataSource, INotifyPropertyChanged
    {
        public string TemplatePath { get; } = ResourcePaths.CLAN_WARS_PLAYER_HEALTH_CELL;
        public float CellSize { get; } = 5f;
        public int TemplateId { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        [UIValue(nameof(PlayerName))]
        public string PlayerName => playerName;

        [UIValue(nameof(Health))]
        public string Health => $"{health:F1}";
    }

    internal class WarMapCellData(string mapName, float complexity, APCategory? category, string playerPB) : ICellDataSource, INotifyPropertyChanged
    {
        public string TemplatePath { get; } = ResourcePaths.CLAN_WARS_WAR_MAP_CELL;
        public float CellSize { get; } = 8f;
        public int TemplateId { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        [UIValue(nameof(MapName))]
        public string MapName => mapName;

        [UIValue(nameof(MapComplexity))]
        public string MapComplexity => $"Complexity: {complexity:F2}";

        [UIValue(nameof(MapCategory))]
        public string MapCategory => category?.ToString() ?? "Unknown";

        [UIValue(nameof(PlayerPB))]
        public string PlayerPB => playerPB;
    }
}
