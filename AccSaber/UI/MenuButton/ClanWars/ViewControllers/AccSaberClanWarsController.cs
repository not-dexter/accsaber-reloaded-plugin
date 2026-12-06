using System;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.Models.WarModels;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using IPA.Utilities.Async;
using Zenject;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers
{
    [ViewDefinition("AccSaber.UI.MenuButton.ClanWars.Views.AccSaberClanWarsView.bsml")]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberClanWarsView.bsml")]
    internal class AccSaberClanWarsController : BSMLSafeAutomaticViewController, IInitializable
    {
        public ObjectCacher<Guid, AccSaberClanWarDetails> WarCacher { get; } = new();
        public Guid PlayerClan { get; private set; }

        [Inject] private readonly AccSaberStore store = null!;
        [Inject] private readonly AccSaberClanWarFightersController _fightersController = null!;

        [UIComponent(nameof(MapList))] private readonly MyCustomCellListTableData MapList = null!;
        [UIComponent(nameof(WarList))] private readonly MyCustomCellListTableData WarList = null!;

        [UIValue(nameof(WarCells))]
        private readonly NotifyList<ICellDataSource> WarCells = [];

        [UIValue(nameof(MapCells))]
        private readonly NotifyList<ICellDataSource> MapCells = [];

        [UIValue(nameof(InWarList))]
        public bool InWarList
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged();
                InWarDetails = !value;
            }
        } = true;

        [UIValue(nameof(InWarDetails))]
        public bool InWarDetails
        {
            get;
            set
            {
                if (field == value)
                    return;

                field = value;
                NotifyPropertyChanged(nameof(InWarDetails));
                InWarList = !value;
            }
        } = false;

        [UIAction("#post-parse")]
        private void PostParse()
        {
            WarCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(WarCells));
                WarList.ReloadTemplates();
            };
            MapCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(MapCells));
                MapList.ReloadTemplates();
            };
        }

        [UIAction(nameof(WarSelected))]
        private void WarSelected(ICellDataSource cell)
        {
            if (cell is WarCellData warCell)
            {
                async Task LoadDetails()
                {
                    await LoadWarDetails(warCell.War.Id);
                    InWarDetails = true;
                }

                UnityMainThreadTaskScheduler.Factory.StartNew(LoadDetails);
            }
        }

        [UIAction(nameof(BackToWarList))]
        private void BackToWarList()
        {
            _mainThreadDispatcher.EnqueueAction(() =>
            {
                InWarList = true;
                InWarDetails = false;
                _fightersController.IsActive = false;
            });
        }

        private async Task LoadWarDetails(Guid warId)
        {
            AccSaberClanWarDetails? warDetails = null;

            if (WarCacher.ContainsKey(warId))
            {
                warDetails = WarCacher.GetCachedItem(warId);
            }
            else
            {
                warDetails = await APIHandler.CallAPI_Json<AccSaberClanWarDetails>(
                    string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS, warId), AccsaberAPI.Throttler);

                if (warDetails is not null)
                    WarCacher.CacheItemPermanently(warId, warDetails);
            }

            if (warDetails is null)
            {
                Plugin.Log.Warn("Failed to load war details.");
                return;
            }

            _mainThreadDispatcher.EnqueueAction(() =>
            {
                MapCells.Clear();
                MapCells.AddRange([.. warDetails.Pool.Select(pool => new WarMapCellData(
                    pool.Difficulty.SongName,
                    pool.Difficulty.Complexity,
                    pool.Difficulty.Category,
                    pool.ViewerScore is not null ? $"{pool.ViewerScore.Accuracy * 100:F2}%" : "No Score"))]);

                if (!Equals(MapCells, MapList.Data))
                    MapList.Data = MapCells;
            });

            _mainThreadDispatcher.EnqueueAction(() => _ = _fightersController.SetWarData(warDetails));
        }

        /// <summary>
        /// Loads the all wars that the player is in and caches them for the beat saber session.
        /// </summary>
        /// <returns>The task for loading these wars.</returns>
        private async Task LoadWars()
        {
#if DEBUG
            PlayerClan = new("17bf2136-cf0b-42bf-b832-777107649377");
#else
            AccSaberPlayer player = await store.GetCurrentUserAsync();
            PlayerClan = player.Clan.Id;
#endif

            AccSaberPagedContent<AccSaberClanWar>? wars = await APIHandler.CallAPI_Json<AccSaberPagedContent<AccSaberClanWar>>(
                string.Format(HelpfulPaths.APAPI_CLAN_WARS, PlayerClan, 0, 20), AccsaberAPI.Throttler);

            if (wars is null || wars.Content is null)
            {
                Plugin.Log.Warn("Failed to load clan wars.");
                return;
            }

            if (wars.Content.Count == 0)
            {
                Plugin.Log.Info("Player is not in any wars currently.");
                return;
            }

            foreach (AccSaberClanWar war in wars.Content)
            {
                if (!WarCacher.ContainsKey(war.Id))
                {
                    AccSaberClanWarDetails? warDetails = await APIHandler.CallAPI_Json<AccSaberClanWarDetails>(
                        string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS, war.Id), AccsaberAPI.Throttler);

                    if (warDetails is not null)
                        WarCacher.CacheItemPermanently(war.Id, warDetails);
                }
            }

            _mainThreadDispatcher.EnqueueAction(() =>
            {
                WarCells.Clear();
                WarCells.AddRange(wars.Content.Select(war => new WarCellData(war)));
            });
        }

        public void Initialize() => _ = LoadWars();
    }
}
