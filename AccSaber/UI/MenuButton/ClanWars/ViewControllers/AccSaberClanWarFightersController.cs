using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Consts;
using AccSaber.Models.WarModels;
using AccSaber.UI.MenuButton.ClanWars.ViewControllers.Cells;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using Zenject;
using AccSaber.Utils;

#if !DEBUG
using AccSaber.Managers;
using AccSaber.Models.PlayerModels;
#endif

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers
{
    [ViewDefinition(ResourcePaths.CLAN_WARS_FIGHTER_VIEW)]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberClanWarFightersView.bsml")]
    internal class AccSaberClanWarFightersController : BSMLSafeAutomaticViewController
    {
#if !DEBUG
        [Inject] private readonly AccSaberStore store = null!;
#endif

        [Inject] private readonly APIHandler api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler throttler = null!;

        private readonly AsyncLock setWarDataLock = new();

        [UIValue(nameof(PlayerInfoCellData))]
        private readonly string PlayerInfoCellData = BeatSaberMarkupLanguage.Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.CLAN_WARS_PLAYER_INFO_CELL);

        [UIComponent(nameof(DefendingList))] private readonly CustomCellListTableData DefendingList = null!;
        [UIComponent(nameof(AttackingList))] private readonly CustomCellListTableData AttackingList = null!;

        [UIValue(nameof(DefendingCells))] private NotifyList<object> DefendingCells { get; set; } = [];
        [UIValue(nameof(AttackingCells))] private NotifyList<object> AttackingCells { get; set; } = [];

        [UIValue(nameof(IsActive))]
        public bool IsActive
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged();
            }
        } = false;

        [UIAction("#post-parse")]
        private void PostParse()
        {
            DefendingCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(DefendingCells));
                _mainThreadDispatcher.EnqueueAction(DefendingList.TableView().ReloadData);
            };

            AttackingCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(AttackingCells));
                _mainThreadDispatcher.EnqueueAction(AttackingList.TableView().ReloadData);
            };
        }

        public async Task SetWarData(AccSaberClanWarDetails warDetails)
        {
            using AsyncLock.Releaser locker = await setWarDataLock.LockAsync();

#if DEBUG
            string playerId = warDetails.War.LeadPlayer.PlayerId;
#else
            AccSaberPlayer player = await store.GetCurrentUserAsync();
            string playerId = player.PlayerId;
#endif

            Guid warId = warDetails.War.Id;

            DefendingCells.Clear();
            AttackingCells.Clear();

            DefendingCells.AddRange((await warDetails.War.DefendingClanData.LeadClan.GetWarringMembers(warId, playerId, api, throttler)).Select(f => new PlayerInfoCell(f)));
            AttackingCells.AddRange((await warDetails.War.AttackingClanData.LeadClan.GetWarringMembers(warId, playerId, api, throttler)).Select(f => new PlayerInfoCell(f)));

            _mainThreadDispatcher.EnqueueAction(() => IsActive = true);
        }
    }
}
