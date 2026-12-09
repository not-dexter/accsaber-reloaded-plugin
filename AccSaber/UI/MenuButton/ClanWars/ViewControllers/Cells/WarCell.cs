using AccSaber.Models.WarModels;
using BeatSaberMarkupLanguage.Attributes;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers.Cells
{
    internal class WarCell(AccSaberClanWar war) : Utils.Abstract.OneSourceCell<AccSaberClanWar>(war)
    {
        [UIValue(nameof(WarName))]
        public string WarName { get; } = $"War #{war.Id.ToString()[..8]}";

        [UIValue(nameof(WarStatus))]
        public const string WarStatus = "Active";

        [UIValue(nameof(DefendingClan))]
        public readonly string DefendingClan = war.DefendingClanData?.LeadClan?.Name ?? "Unknown";

        [UIValue(nameof(AttackingClan))]
        public readonly string AttackingClan = war.AttackingClanData?.LeadClan?.Name ?? "Unknown";
    }
}
