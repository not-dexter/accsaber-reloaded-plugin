using AccSaber.Models.WarModels;
using BeatSaberMarkupLanguage.Attributes;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers.Cells
{
    internal class PlayerInfoCell(AccSaberWarringClanMember member) : Utils.Abstract.OneSourceCell<AccSaberWarringClanMember>(member)
    {
        [UIValue(nameof(PlayerName))]
        public readonly string PlayerName = member.Player.PlayerName;

        [UIValue(nameof(Health))]
        public readonly string Health = $"<color=#F55>{member.Guard:F1} {Consts.ResourcePaths.Heart}</color>";

        [UIValue(nameof(HitAmount))]
        public readonly string HitAmount = member.StrikePreview is null ? string.Empty : $"<color=yellow>{member.StrikePreview.Damage:F1} On Hit</color>";

        [UIValue(nameof(HitsLeft))]
        public readonly string HitsLeft = member.StrikePreview is null ? string.Empty : $"<color=orange>{member.StrikePreview.HitsToBreak:N0} Hits To Break</color>";
    }
}
