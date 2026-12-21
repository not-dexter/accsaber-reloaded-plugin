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
using AccSaber.UI.MenuButton.ClanWars.ViewControllers.Cells;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using HMUI;
using IPA.Utilities.Async;
using Zenject;

namespace AccSaber.UI.MenuButton.ClanWars.ViewControllers
{
    [ViewDefinition(ResourcePaths.CLAN_WARS_MAIN_VIEW)]
    [HotReload(RelativePathToLayout = @"..\Views\AccSaberClanWarsView.bsml")]
    internal class AccSaberClanWarsController : BSMLSafeAutomaticViewController, IInitializable
    {
        public ObjectCacher<Guid, AccSaberClanWarDetails> WarCacher { get; } = new();
        public Guid? PlayerClan { get; private set; }

        private readonly AsyncLock loadWarsLock = new();
        private readonly AsyncLock buttonLock = new();

        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler _throttler = null!;
        [Inject] private readonly AccSaberStore _store = null!;
        [Inject] private readonly AccSaberClanWarFightersController _fightersController = null!;
        [Inject] private readonly LevelUtils _levelUtils = null!;
        [Inject] private readonly AccSaberClanWarsFlow _flowCoordinator = null!;
        [Inject] private readonly AccSaberLeaderboardViewController _leaderboardController = null!;

        [UIComponent(nameof(MapList))] private readonly CustomCellListTableData MapList = null!;
        [UIComponent(nameof(WarList))] private readonly CustomCellListTableData WarList = null!;

        [UIValue(nameof(WarCells))]
        private readonly NotifyList<object> WarCells = [];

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
        private readonly string MapCellData = BeatSaberMarkupLanguage.Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.CLAN_WARS_WAR_MAP_CELL);

        [UIValue(nameof(WarCellData))]
        private readonly string WarCellData = BeatSaberMarkupLanguage.Utilities.GetResourceContent(Assembly.GetExecutingAssembly(), ResourcePaths.CLAN_WARS_WAR_CELL);

        [UIAction("#post-parse")]
        private void PostParse()
        {
            WarCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(WarCells));
                _mainThreadDispatcher.EnqueueAction(WarList.TableView().ReloadData);
            };
            MapCells.OnAdd += () =>
            {
                NotifyPropertyChanged(nameof(MapCells));
                _mainThreadDispatcher.EnqueueAction(MapList.TableView().ReloadData);
            };
        }

#pragma warning disable IDE0060
        [UIAction(nameof(WarSelected))]
        private void WarSelected(TableView table, object cellObj)
        {
            if (cellObj is WarCell warCell)
            {
                async Task LoadDetails()
                {
                    await LoadWarDetails(warCell.Source.Id);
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
            if (cellObj is not WarMapCell mapCellData)
                return;

            AsyncLock.Releaser? locker = await buttonLock.TryLockAsync();

            if (locker is null)
                return;

            using (locker)
            {
                _leaderboardController.QueueFilterType(LeaderboardDisplayType.Enemies);
                await _levelUtils.GoToSong(mapCellData.Difficulty.DifficultyId, null, () => _flowCoordinator.ExitToMainMenu());

            }
        }
#pragma warning restore IDE0060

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

                warDetails = await _api.CallAPI_Json<AccSaberClanWarDetails>(
                    string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS, warId, player.PlayerId), _throttler);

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
                MapCells.AddRange([.. warDetails.Pool.Select(pool => new WarMapCell(
                    pool.Difficulty,
                    pool.ViewerScore?.Accuracy))]);
            });

            _mainThreadDispatcher.EnqueueAction(() => _ = _fightersController.SetWarData(warDetails));
        }

        /// <summary>
        /// Loads the all wars that the player is in and caches them for the beat saber session.
        /// </summary>
        /// <returns>The task for loading these wars.</returns>
        private async Task LoadWars()
        {
            using AsyncLock.Releaser locker = await loadWarsLock.LockAsync();

            AccSaberPlayer player = await _store.GetCurrentUserAsync();

#if DEBUG
            // For debugging purposes, just get the first active war.
            AccSaberPagedContent<AccSaberClanWar>? activeWar = await _api.CallAPI_Json<AccSaberPagedContent<AccSaberClanWar>>(
                HelpfulPaths.APAPI + "clans/wars?page=0&size=1&open=true", _throttler);

            if (activeWar is null || activeWar.Content is null)
            {
                Plugin.Log.Warn("No active wars at all currently, good luck testing.");
                return;
            }

            PlayerClan = activeWar.Content.First().AttackingClanData.LeadClan.Id;
#else
            PlayerClan = player.Clan?.Id;

            if (PlayerClan is null)
            {
                Plugin.Log.Warn("Player is not in a clan.");
                return;
            }
#endif

            AccSaberPagedContent<AccSaberClanWar>? wars = await _api.CallAPI_Json<AccSaberPagedContent<AccSaberClanWar>>(
                string.Format(HelpfulPaths.APAPI_CLAN_WARS, PlayerClan, 0, 20), _throttler);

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
                    AccSaberClanWarDetails? warDetails = await _api.CallAPI_Json<AccSaberClanWarDetails>(
                        string.Format(HelpfulPaths.APAPI_CLAN_WAR_DETAILS, war.Id, player.PlayerId), _throttler);

                    if (warDetails is not null)
                        WarCacher.CacheItemPermanently(war.Id, warDetails);
                }
            }

            _mainThreadDispatcher.EnqueueAction(() =>
            {
                WarCells.Clear();
                WarCells.AddRange(wars.Content.Select(war => new WarCell(war)));
            });
        }

        public void Initialize() => _ = LoadWars();
    }
}
