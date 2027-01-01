using System;
using System.Runtime.Serialization;
using AccSaber.Models.Base;
using AccSaber.Models.CacheModels;
using AccSaber.Utils;
using AccSaber.Utils.JsonConverters;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models
{
    [UsedImplicitly]
    internal class AccSaberBasicDifficulty : CategoryModel, IEquatable<AccSaberBasicDifficulty>, IComparable<AccSaberBasicDifficulty>, IComparable
    {
        [JsonIgnore]
        public BeatmapDifficulty Difficulty { get; set; }

        [JsonProperty("id")]
        public Guid DifficultyId { get; set; }

        [JsonProperty("songHash")]
        public string Hash { get; set; } = null!;

        [JsonProperty("songName")]
        public string SongName { get; set; } = null!;

        [JsonProperty("difficulty"), JsonConverter(typeof(EnumJsonConverter<ReloadedDifficulty>))]
        public ReloadedDifficulty? ReloadedDifficulty { get; set; }

        [JsonProperty("characteristic")]
        public string Characteristic { get; set; } = string.Empty;

        [JsonProperty("complexity")]
        public float Complexity { get; set; }

        [JsonProperty("categoryCode")]
        public string CategoryCode { get; set; } = string.Empty;

        [JsonIgnore]
        public override APCategory? Category { get; set; }

        // [JsonProperty("ssLeaderboardId")]
        // public string? SsLeaderboardId { get; set; }

        // [JsonProperty("blLeaderboardId")]
        // public string? BlLeaderboardId { get; set; }
        [JsonProperty("rankedAt")]
        public DateTime RankedAt { get; set; }

        [JsonIgnore]
        public AccSaberBasicMap? ParentInfo { get; set; }

        public bool Equals(AccSaberBasicDifficulty other) => DifficultyId.Equals(other.DifficultyId);

        public virtual int CompareTo(AccSaberBasicDifficulty other) => RankedAt.CompareTo(other.RankedAt);

        public override bool Equals(object obj) => obj is AccSaberBasicDifficulty other && Equals(other);

        public int CompareTo(object obj) => obj is AccSaberBasicDifficulty other ? CompareTo(other) : 1;

        public override int GetHashCode() => DifficultyId.GetHashCode();

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            Difficulty = EnumUtils.ReloadedDiffToDiff(ReloadedDifficulty);

            if (string.IsNullOrEmpty(Characteristic))
            {
                Characteristic = "Standard";
            }
        }

        protected override void CategorySetup(CategoryUtils categoryHelper)
        {
            if (CategoryCode is not null)
                Category = categoryHelper.ReloadedCategoryToCategory(CategoryCode);
        }

        [OnSerializing]
        private void OnSerializing(StreamingContext context)
        {
            Hash = null!;

            if (string.Equals(Characteristic, "Standard", StringComparison.OrdinalIgnoreCase))
            {
                Characteristic = null!;
            }
        }
    }
}
