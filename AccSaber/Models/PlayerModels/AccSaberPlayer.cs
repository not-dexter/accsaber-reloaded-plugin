using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Models.Base;
using AccSaber.Models.ItemModels;
using AccSaber.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.PlayerModels
{
    [UsedImplicitly]
    internal sealed class AccSaberPlayer : IModel, IEquatable<AccSaberPlayer>
    {
        [JsonIgnore]
        private Task? loadStatDiffs = null;

        [JsonIgnore]
        private Task? loadItems = null;

        [JsonProperty("avatarUrl")]
        public string? AvatarUrl { get; set; }

        [JsonProperty("clan")]
        public AccSaberClan? Clan { get; set; }

        [JsonProperty("banned")]
        public bool Banned { get; set; }

        [JsonProperty("country")]
        public string Country { get; set; } = null!;

        [JsonProperty("createdAt")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("hmd")]
        public string Headset { get; set; } = null!;

        [JsonProperty("id")]
        public string PlayerId { get; set; } = null!;

        [JsonProperty("lastActiveTime")]
        public DateTime LastActiveTime { get; set; }

        [JsonProperty("levelData")]
        public AccSaberPlayerLevelData LevelData { get; set; } = null!;

        [JsonProperty("name")]
        public string PlayerName { get; set; } = null!;

        [JsonProperty("playerInactive")]
        public bool PlayerInactive { get; set; }

        // relations

        [JsonProperty("statistics")]
        public List<AccSaberPlayerStats>? Statistics { get; set; }

        // xpCountryRanking, xpRanking

        [JsonIgnore]
        public AccSaberEquippedItems? Items;

        public AccSaberPlayerStats? GetStat(APCategory category) => Statistics?.FirstOrDefault(stat => stat.Category == category);

        public Task LoadStatDiffs(APIHandler api, Throttler throttler, CategoryUtils utils)
        {
            if (loadStatDiffs is null)
            {
                loadStatDiffs = LoadStatDiffsFunc(api, throttler, utils);
                return loadStatDiffs;
            }

            return loadStatDiffs;
        }

        private async Task LoadStatDiffsFunc(APIHandler api, Throttler throttler, CategoryUtils utils)
        {
            if (Statistics is null)
                return;

            foreach (AccSaberPlayerStats stat in Statistics)
            {
                if (stat.Category is null)
                    continue;

                CategoryUtils.CategoryId category_id = utils.CategoryToCategoryId(stat.Category.Value);

                AccSaberPlayerStatsDiff? diff =
                    await api.CallAPI_Json<AccSaberPlayerStatsDiff>(string.Format(HelpfulPaths.APAPI_PLAYER_STATDIFF, PlayerId, category_id.Code), throttler);

                if (diff is not null)
                    stat.StatDiffs = diff;
            }
        }

        public Task LoadItems(APIHandler api, Throttler throttler)
        {
            if (loadItems is null)
            {
                loadItems = LoadPlayerItems(api, throttler);
                return loadItems;
            }

            return loadItems;
        }

        private async Task LoadPlayerItems(APIHandler api, Throttler throttler) =>
            Items = await api.CallAPI_Json<AccSaberEquippedItems>(string.Format(HelpfulPaths.APAPI_PLAYERID_ITEMS_EQUIPPED, PlayerId), throttler);

        public bool Equals(AccSaberPlayer? other) =>
            other is not null && PlayerId == other.PlayerId;

        public override bool Equals(object? obj)
        {
            if (obj is not AccSaberPlayer other)
                return false;
            return PlayerId == other.PlayerId;
        }

        public override int GetHashCode() => PlayerId.GetHashCode();
    }
}
