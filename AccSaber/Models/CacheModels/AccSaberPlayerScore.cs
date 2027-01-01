using System;
using AccSaber.Counter;
using AccSaber.Models.Base;
using AccSaber.Utils;
using AccSaber.Utils.JsonConverters;
using AccSaber.Utils.Misc;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.CacheModels
{
    [UsedImplicitly]
    public class AccSaberPlayerScore : ICategoryModel
    {
        [JsonProperty("rank")]
        public int Rank { get; set; }

        [JsonProperty("personalRank")]
        public int PersonalRank { get; set; } = -1;

        [JsonProperty("coverUrl")]
        public string? CoverUrl { get; set; }

        [JsonProperty("songName")]
        public string SongName { get; set; } = null!;

        [JsonProperty("songAuthor")]
        public string? SongAuthor { get; set; }

        [JsonProperty("difficultyId")]
        public Guid DifficultyId { get; set; }

        [JsonProperty("accuracy")]
        public float Accuracy { get; set; }

        [JsonProperty("ap")]
        public float AP { get; set; }

        [JsonProperty("weightedAp")]
        public float WeightedAp { get; set; } = -1f;

        [JsonProperty("timeSet")]
        public DateTime TimeSet { get; set; }

        [JsonProperty("difficulty"), JsonConverter(typeof(EnumJsonConverter<BeatmapDifficulty>))]
        public BeatmapDifficulty? Difficulty { get; set; } = null;

        [JsonProperty("category"), JsonConverter(typeof(EnumJsonConverter<APCategory>))]
        public APCategory? Category { get; set; } = null;

        public AccSaberPlayerScore() { }

        internal AccSaberPlayerScore(AccSaberLeaderboardEntry score, CategoryUtils utils)
        {
            Rank = score.Rank;
            CoverUrl = score.CoverUrl;
            SongName = score.SongName;
            SongAuthor = score.SongAuthor;
            DifficultyId = score.DifficultyId;
            Accuracy = score.Accuracy;
            AP = score.AP;
            WeightedAp = score.WeightedAp;
            TimeSet = score.TimeSet;
            Difficulty = EnumUtils.ReloadedDiffToDiff(Enum.TryParse(score.Difficulty, out ReloadedDifficulty result) ? result : null);
            Category = utils.ReloadedCategoryIdToCategory(score.CategoryId);
        }

        internal AccSaberPlayerScore(AccSaberBasicPlayerScore score)
        {
            Rank = score.Rank;
            CoverUrl = score.CoverUrl;
            SongName = score.SongName;
            SongAuthor = score.SongAuthor;
            DifficultyId = score.DifficultyId;
            Accuracy = score.Accuracy;
            AP = score.AP;
            TimeSet = score.TimeSet;
        }

        internal void SetWeight(APCalc calc) => WeightedAp = AP * calc.GetWeight(PersonalRank);

        internal void SetWeight(CategoryUtils utils)
        {
            if (Category is null)
                return;

            APCalc? calc = utils.GetCalc(Category.Value);

            if (calc is not null)
                SetWeight(calc);
        }

        internal void SetValues(AccSaberBasicDifficulty diff, CategoryUtils utils)
        {
            if (PersonalRank < 0)
                throw new Exception("Cannot set values without the personal rank being set first.");

            Difficulty = diff.Difficulty;
            Category = diff.Category ?? APCategory.Overall;

            APCalc? calc = utils.GetCalc(Category.Value);
            if (calc is null)
            {
                Plugin.Log.Warn("Failed to set values due to null calculation.");
                return;
            }

            SetWeight(calc);
        }

        internal void SetValues(SerializationHandler handler, CategoryUtils utils) =>
            SetValues(handler.GetDiffById(DifficultyId)!, utils);
    }

    [UsedImplicitly]
    public class AccSaberBasicPlayerScore : IModel
    {
        [JsonProperty("mapDifficultyId")]
        public Guid DifficultyId { get; set; }

        [JsonProperty("songHash")]
        public string Hash { get; set; } = null!;

        [JsonProperty("songName")]
        public string SongName { get; set; } = null!;

        [JsonProperty("songAuthor")]
        public string SongAuthor { get; set; } = null!;

        [JsonProperty("coverUrl")]
        public string CoverUrl { get; set; } = null!;

        // cdnCoverUrl

        [JsonProperty("ssLeaderboardId")]
        public string SsLeaderboardId { get; set; } = null!;

        [JsonProperty("blLeaderboardId")]
        public string BlLeaderboardId { get; set; } = null!;

        [JsonProperty("ap")]
        public float AP { get; set; }

        [JsonProperty("accuracy")]
        public float Accuracy { get; set; }

        [JsonProperty("score")]
        public int Score { get; set; }

        [JsonProperty("maxScore")]
        public int MaxScore { get; set; }

        [JsonProperty("rank")]
        public int Rank { get; set; }

        [JsonProperty("blScoreId")]
        public long BlScoreId { get; set; }

        [JsonProperty("ssScoreId")]
        public long SsScoreId { get; set; }

        [JsonProperty("timeSet")]
        public DateTime TimeSet { get; set; }
    }
}
