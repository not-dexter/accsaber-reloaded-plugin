using System;
using System.Runtime.Serialization;
using AccSaber.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models
{
    [UsedImplicitly]
    internal sealed class AccSaberDifficulty : AccSaberBasicDifficulty
    {
        [JsonProperty("mapId")]
        public Guid MapId { get; set; }

        [JsonProperty("beatsaverCode")]
        public string? BeatsaverCode { get; set; }

        [JsonProperty("blLeaderboardId")]
        public string? BlLeaderboardId { get; set; }

        [JsonProperty("categoryId")]
        public Guid? CategoryId { get; set; }

        // coverUrl, createdAt, mapAuthor, mapId, maxScore, rankedAt, songAuthor, songName, ssLeaderboardId, statistics
        [JsonProperty("status")]
        public string RankedStatus { get; set; } = null!;

        [JsonProperty("criteriaStatus")]
        public string CriteriaStatus { get; set; } = null!;

        [JsonIgnore]
        public MapStatus? Status { get; set; } = null;

        [JsonIgnore]
        public new AccSaberRankedMap? ParentInfo { get; set; }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context) => Status = EnumUtils.RankedStatusToEnum(RankedStatus);

        protected override void CategorySetup(CategoryUtils categoryHelper) => Category ??= categoryHelper.ReloadedCategoryIdToCategory(CategoryId);
    }
}
