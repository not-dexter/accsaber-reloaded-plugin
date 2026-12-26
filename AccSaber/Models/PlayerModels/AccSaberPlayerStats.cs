using System;
using System.Runtime.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Models.Base;
using AccSaber.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;
using Zenject;

namespace AccSaber.Models.PlayerModels
{
    [UsedImplicitly]
    internal class AccSaberPlayerStats : CallerModel
    {
        [JsonIgnore, Inject]
        private readonly CategoryUtils utils = null!;

        [JsonProperty("ap")]
        public float AP { get; set; }

        [JsonProperty("averageAcc")]
        public float AverageAcc { get; set; } = 0f;

        [JsonProperty("averageAp")]
        public float AverageAp { get; set; }

        [JsonProperty("categoryId")]
        public Guid CategoryId { get; set; }

        [JsonIgnore]
        public APCategory? Category { get; set; }

        [JsonProperty("countryRanking")]
        public int CountryRank { get; set; }

        // createdAt

        [JsonProperty("id")]
        public Guid StatId { get; set; }

        [JsonProperty("rankedPlays")]
        public int Plays { get; set; }

        [JsonProperty("ranking")]
        public int Rank { get; set; }

        [JsonProperty("scoreXp")]
        public float ScoreXp { get; set; }

        // topPlayId, updatedAt

        [JsonProperty("userId")]
        public string PlayerId { get; set; } = null!;

        [JsonIgnore]
        public AccSaberPlayerStatsDiff? StatDiffs { get; set; }

        public async Task<bool> LoadStatDiff(CancellationToken ct = default)
        {
            if (StatDiffs is not null)
                return false;

            await utils.LoadTask;

            APCategory category = utils.ReloadedCategoryIdToCategory(CategoryId);

            StatDiffs = await api.CallAPI_Json<AccSaberPlayerStatsDiff>(string.Format(HelpfulPaths.APAPI_PLAYER_STATDIFF, PlayerId, utils.CategoryToCategoryId(category).Code), throttler, ct: ct);

            return StatDiffs is not null;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context) => Category = utils.ReloadedCategoryIdToCategoryNullable(CategoryId);
    }
}
