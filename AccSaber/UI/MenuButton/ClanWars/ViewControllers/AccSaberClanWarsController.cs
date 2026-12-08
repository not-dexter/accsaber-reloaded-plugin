using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Consts;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.Models.PlayerModels;
using AccSaber.Models.WarModels;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons.Components;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using HMUI;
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

        private readonly AsyncLock buttonLock = new();

        [Inject] private readonly AccSaberStore _store = null!;
        [Inject] private readonly AccSaberClanWarFightersController _fightersController = null!;
        [Inject] private readonly LevelUtils _levelUtils = null!;
        [Inject] private readonly AccSaberClanWarsFlow _flowCoordinator = null!;
        [Inject] private readonly AccSaberLeaderboardViewController _leaderboardController = null!;

        [UIComponent(nameof(MapList))] private readonly CustomCellListTableData MapList = null!;
        [UIComponent(nameof(WarList))] private readonly MyCustomCellListTableData WarList = null!;

        [UIValue(nameof(WarCells))]
        private readonly NotifyList<ICellDataSource> WarCells = [];

        [UIValue(nameof(MapCells))]
        private readonly NotifyList<object> MapCells = [];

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

        [UIValue(nameof(MapCellData))]
        private static readonly string MapCellData = BeatSaberMarkupLanguage.Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.CLAN_WARS_WAR_MAP_CELL);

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
                MapList.TableView.ReloadData();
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

        [UIAction(nameof(MapSelected))]
        private async void MapSelected(TableView table, object cellObj)
        {
            if (cellObj is not WarMapCellData mapCellData)
                return;

            AsyncLock.Releaser? locker = await buttonLock.TryLockAsync();

            if (locker is null)
                return;

            using (locker)
            {
                _leaderboardController.QueueFilterType(LeaderboardDisplayType.Enemies);
                await _levelUtils.GoToSong(mapCellData.DiffId, null, () => _flowCoordinator.ExitToMainMenu());

            }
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
                AccSaberPlayer player = await _store.GetCurrentUserAsync();

                warDetails = await APIHandler.CallAPI_Json<AccSaberClanWarDetails>(
                    string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS + "?as={1}", warId, player.PlayerId), AccsaberAPI.Throttler);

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
                    pool.Difficulty.DifficultyId,
                    pool.Difficulty.Complexity,
                    pool.Difficulty.Category,
                    pool.ViewerScore?.Accuracy))]);

                // if (!Equals(MapCells, MapList.Data))
                //    MapList.Data = MapCells;
            });

            _mainThreadDispatcher.EnqueueAction(() => _ = _fightersController.SetWarData(warDetails));
        }

        /// <summary>
        /// Loads the all wars that the player is in and caches them for the beat saber session.
        /// </summary>
        /// <returns>The task for loading these wars.</returns>
        private async Task LoadWars()
        {
            AccSaberPlayer player = await _store.GetCurrentUserAsync();

#if DEBUG
            // For debugging purposes, just get the first active war.
            AccSaberPagedContent<AccSaberClanWar>? activeWar = await APIHandler.CallAPI_Json<AccSaberPagedContent<AccSaberClanWar>>(
                HelpfulPaths.APAPI + "clans/wars?page=0&size=1&open=true", AccsaberAPI.Throttler);

            if (activeWar is null || activeWar.Content is null)
            {
                Plugin.Log.Warn("No active wars at all currently, good luck testing.");
                return;
            }

            PlayerClan = activeWar.Content.First().AttackingClanData.LeadClan.Id;
#else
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
                        string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS + "?as={1}", war.Id, player.PlayerId), AccsaberAPI.Throttler);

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
