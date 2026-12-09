using AccSaber.Consts;
using AccSaber.Models;
using AccSaber.Utils;
using BeatSaberMarkupLanguage.Attributes;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers.Cells
{
    internal class WarMapCell(AccSaberBasicDifficulty diff, float? playerPercent) : Utils.Safety.SafeNotifyPropertyChanged
    {
        public readonly AccSaberBasicDifficulty Difficulty = diff;

        [UIValue(nameof(MapName))]
        public readonly string MapName = diff.SongName;

        [UIValue(nameof(MapComplexity))]
        public readonly string MapComplexity = $"<color={ColorUtils.RANK}>{diff.Complexity:F2} " + ResourcePaths.Star + "</color>";

        [UIValue(nameof(MapCategory))]
        public readonly string MapCategory = diff.Category?.ToString() is string s ? $"<color={diff.Category.ToColor()}>{s}</color>" : "Unknown";

        [UIValue(nameof(PlayerPB))]
        public readonly string PlayerPB = playerPercent is null ? "<color=red>No Score.</color>" : $"<color={ColorUtils.ACC}>{playerPercent.Value * 100f:F2}%</color>";
    }
}
