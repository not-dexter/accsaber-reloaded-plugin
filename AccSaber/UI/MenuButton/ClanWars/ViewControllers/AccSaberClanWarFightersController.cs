using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.Models.WarModels;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using Zenject;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers
{
    [ViewDefinition("AccSaber.UI.MenuButton.ClanWars.Views.AccSaberClanWarFightersView.bsml")]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberClanWarFightersView.bsml")]
    internal class AccSaberClanWarFightersController : BSMLSafeAutomaticViewController
    {
        [Inject] private readonly MainThreadDispatcher dispatcher = null!;

        [UIComponent(nameof(DefendingList))] private readonly MyCustomCellListTableData DefendingList = null!;
        [UIComponent(nameof(AttackingList))] private readonly MyCustomCellListTableData AttackingList = null!;

        [UIValue(nameof(DefendingCells))] private List<ICellDataSource> DefendingCells { get; set; } = [];
        [UIValue(nameof(AttackingCells))] private List<ICellDataSource> AttackingCells { get; set; } = [];

        [UIValue(nameof(IsActive))]
        public bool IsActive
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged(nameof(IsActive));
            }
        } = false;

        [UIAction("#post-parse")]
        private void PostParse()
        {

        }

        public async Task SetWarData(AccSaberClanWarDetails warDetails)
        {
            Guid warId = warDetails.War.Id;

            DefendingCells = [.. (await warDetails.War.DefendingClanData.LeadClan.GetWarringMembers(warId)).Select(f => new PlayerHealthCellData(f.Player.PlayerName, f.Guard))];
            AttackingCells = [.. (await warDetails.War.AttackingClanData.LeadClan.GetWarringMembers(warId)).Select(f => new PlayerHealthCellData(f.Player.PlayerName, f.Guard))];

            dispatcher.EnqueueAction(() =>
            {
                DefendingList.Data = DefendingCells;
                AttackingList.Data = AttackingCells;

                IsActive = true;
            });
        }
    }
}
