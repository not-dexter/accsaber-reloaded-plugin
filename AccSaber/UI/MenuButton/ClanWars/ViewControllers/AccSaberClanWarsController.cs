using System;
using System.Collections.Generic;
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
        [Inject] private readonly MainThreadDispatcher dispatcher = null!;
        [Inject] private readonly AccSaberClanWarFightersController _fightersController = null!;

        [UIValue(nameof(WarCells))] private List<ICellDataSource> WarCells { get; set; } = [];
        [UIValue(nameof(MapCells))] private List<ICellDataSource> MapCells { get; set; } = [];

        [UIValue(nameof(InWarList))]
        public bool InWarList
        {
            get;
            set
            {
                field = value;
                NotifyPropertyChanged(nameof(InWarList));
            }
        } = true;
        [UIValue(nameof(InWarDetails))]
        public bool InWarDetails
        {
            get;
            set
            {
                field = value;
                NotifyPropertyChanged(nameof(InWarDetails));
            }
        } = false;


        [UIAction("#post-parse")]
        private void PostParse()
        {

        }

        [UIAction(nameof(WarSelected))]
        private void WarSelected(ICellDataSource cell)
        {
            if (cell is WarCellData warCell)
            {
                UnityMainThreadTaskScheduler.Factory.StartNew(
                    async () => await LoadWarDetails(warCell.War.Id)
                        .ContinueWith(task =>
                        {
                            InWarList = false;
                            InWarDetails = true;
                        }));
            }
        }

        [UIAction(nameof(BackToWarList))]
        private void BackToWarList()
        {
            InWarList = true;
            InWarDetails = false;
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

            dispatcher.EnqueueAction(() =>
            {
                MapCells = [.. warDetails.Pool.Select(pool => new WarMapCellData(
                    pool.Difficulty.SongName,
                    pool.Difficulty.Complexity,
                    pool.Difficulty.Category,
                    pool.ViewerScore is not null ? $"{pool.ViewerScore.Accuracy * 100:F2}%" : "No Score"
                ))];
                NotifyPropertyChanged(nameof(MapCells));
            });
            dispatcher.EnqueueAction(() => _ = _fightersController.SetWarData(warDetails));
        }

        private void AddWarCell(AccSaberClanWar war)
        {
            WarCells.Add(new WarCellData(war));
            NotifyPropertyChanged(nameof(WarCells));
        }

        /// <summary>
        /// Loads the all wars that the player is in and caches them for the beat saber session.
        /// </summary>
        /// <returns>The task for loading these wars.</returns>
        private async Task LoadWars()
        {
#if DEBUG
            PlayerClan = new("18723af7-b512-4d72-b1cf-24341868efc1");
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
                Plugin.Log.Warn("Player is not in any wars currently.");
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

            dispatcher.EnqueueAction(() =>
            {
                WarCells.AddRange(wars.Content.Select(war => new WarCellData(war)));
                NotifyPropertyChanged(nameof(WarCells));
            });
        }
        public void Initialize() => _ = LoadWars();
    }
}
