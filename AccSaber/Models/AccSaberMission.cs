using System;
using System.Runtime.Serialization;
using AccSaber.Models.Base;
using AccSaber.Models.ItemModels;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models
{
    // Based on: https://github.com/accsaber/accsaber-reloaded-backend/blob/main/src/main/java/com/accsaber/backend/model/entity/mission/UserMission.java
    [UsedImplicitly]
    internal class AccSaberMission : CategoryModel
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("personal")]
        public bool Personal { get; set; } = true;

        [JsonProperty("name")]
        public string Name { get; set; } = null!;

        [JsonProperty("description")]
        public string Description { get; set; } = null!;

        [JsonIgnore]
        public string? ExtraText { get; set; }

        [JsonProperty("type")]
        public string TypeStr { get; set; } = string.Empty;

        [JsonIgnore]
        public MissionType? Type { get; set; }

        [JsonProperty("pool")]
        public string Pool { get; set; } = null!; // Daily, Weekly, Event

        [JsonProperty("status")]
        public string StatusStr { get; set; } = string.Empty;

        [JsonIgnore]
        public MissionStatus? Status { get; set; }

        [JsonIgnore]
        public bool Completed => Status is MissionStatus.completed;

        [JsonProperty("band")]
        public string BandStr { get; set; } = string.Empty;

        [JsonIgnore]
        public MissionBand? Band { get; set; }

        [JsonProperty("categoryId")]
        public Guid? CategoryId { get; set; }

        [JsonIgnore]
        public override APCategory? Category { get; set; }

        [JsonProperty("categoryCode")]
        public string? CategoryCode { get; set; }

        [JsonProperty("targetMapDifficultyId")]
        public Guid? TargetMapDifficultyId { get; set; }

        [JsonProperty("targetMapSongName")]
        public string? TargetMapSongName { get; set; }

        [JsonProperty("targetPlayerId")]
        public string? TargetPlayerId { get; set; }

        [JsonProperty("targetPlayerName")]
        public string? TargetPlayerName { get; set; }

        [JsonProperty("targetAcc")]
        public float? TargetAcc { get; set; }

        [JsonProperty("targetAp")]
        public float? TargetAp { get; set; }

        [JsonProperty("targetScore")]
        public int? TargetScore { get; set; }

        [JsonProperty("targetCount")]
        public int? TargetCount { get; set; }

        [JsonProperty("targetXp")]
        public int? TargetXp { get; set; }

        [JsonProperty("targetThresholdAp")]
        public float? TargetThresholdAp { get; set; }

        [JsonProperty("targetStreak")]
        public int? TargetStreak { get; set; }

        [JsonProperty("targetRankedBefore")]
        public DateTime? TargetRankedBefore { get; set; }

        [JsonProperty("targetRankedAfter")]
        public DateTime? TargetRankedAfter { get; set; }

        [JsonProperty("targetRankedRange")]
        public DateRange? TargetRankedRange { get; set; }

        [JsonProperty("targetPlayedBefore")]
        public DateTime? TargetPlayedBefore { get; set; }

        [JsonProperty("targetPlayedAfter")]
        public DateTime? TargetPlayedAfter { get; set; }

        [JsonProperty("targetPlayedRange")]
        public DateRange? TargetPlayedRange { get; set; }

        [JsonProperty("targetCuratedOnly")]
        public bool? TargetCuratedOnly { get; set; }

        [JsonProperty("progressCount")]
        public int ProgressCount { get; set; }

        [JsonProperty("xpReward")]
        public int? XpReward { get; set; }

        [JsonProperty("itemReward")]
        public AccSaberItemReference? ItemReward { get; set; }

        [JsonProperty("assignedAt")]
        public DateTime AssignedAt { get; set; }

        [JsonProperty("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        [JsonProperty("completedAt")]
        public DateTime CompletedAt { get; set; }

        [JsonIgnore]
        public MissionPool? MissionPool { get; set; }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            MissionPool = Enum.TryParse(Pool, true, out MissionPool pool) ? pool : null;
            Type = Enum.TryParse(TypeStr, true, out MissionType type) ? type : null;
            Band = Enum.TryParse(BandStr, true, out MissionBand band) ? band : null;
            Status = Enum.TryParse(StatusStr, true, out MissionStatus status) ? status : null;

            if (TargetRankedRange is null && (TargetRankedBefore is not null || TargetRankedAfter is not null))
                TargetRankedRange = new(TargetRankedBefore, TargetRankedAfter);

            if (TargetPlayedRange is null && (TargetPlayedBefore is not null || TargetPlayedAfter is not null))
                TargetPlayedRange = new(TargetPlayedBefore, TargetPlayedAfter);
        }

        protected override void CategorySetup(CategoryUtils categoryHelper) => Category = categoryHelper.ReloadedCategoryIdToCategory(CategoryId);

        public AccSaberMission() : base() { }

        public AccSaberMission(AccSaberMapOfTheDay motd)
        {
            Personal = false;
            Name = "Map of the Day";
            Description = $"Play {motd.Map.SongName} ({motd.Map.Difficulty}).";
            ExtraText = $"Playing will increase the payout by {motd.XpPerPlayer} xp.";
            TypeStr = MissionType.PLAY_SPECIFIC_MAP.ToString();
            Type = MissionType.PLAY_SPECIFIC_MAP;
            Status = motd.EndsAt < DateTime.UtcNow ? MissionStatus.expired : motd.Finished ? MissionStatus.completed : MissionStatus.active;
            BandStr = MissionBand.motd.ToString();
            Band = MissionBand.motd;
            CategoryId = motd.Map.CategoryId;
            Category = motd.Map.Category;
            TargetMapDifficultyId = motd.Map.DifficultyId;
            XpReward = motd.Xp;
            AssignedAt = motd.EndsAt.AddDays(-1);
            ExpiresAt = motd.EndsAt;
            CompletedAt = motd.Finished ? DateTime.UtcNow : DateTime.MinValue;
            Pool = Utils.MissionPool.Daily.ToString();
            MissionPool = Utils.MissionPool.Daily;
        }
    }

    [UsedImplicitly]
    internal class AccSaberMissionResponse : CategoryModel
    {

        [JsonProperty("userId")]
        public string UserId { get; set; } = null!;

        [JsonProperty("userName")]
        public string UserName { get; set; } = null!;

        [JsonProperty("userCountry")]
        public string UserCountry { get; set; } = null!;

        [JsonProperty("userAvatarUrl")]
        public string UserAvatarUrl { get; set; } = null!;

        [JsonProperty("completedAt")]
        public DateTime CompletedAt { get; set; }

        [JsonProperty("missionId")]
        public string MissionId { get; set; } = null!;

        [JsonProperty("templateId")]
        public string TemplateId { get; set; } = null!;

        [JsonProperty("templateCode")]
        public string TemplateCode { get; set; } = null!;

        [JsonProperty("templateDescription")]
        public string TemplateDescription { get; set; } = null!;

        [JsonProperty("type")]
        public string Type { get; set; } = null!;

        [JsonProperty("pool")]
        public string Pool { get; set; } = null!;

        [JsonProperty("band")]
        public string Band { get; set; } = null!;

        [JsonProperty("categoryId")]
        public string CategoryId { get; set; } = null!;

        [JsonProperty("categoryCode")]
        public string CategoryCodeStr { get; set; } = string.Empty;

        [JsonIgnore]
        public override APCategory? Category { get; set; }

        [JsonProperty("targetMapDifficultyId")]
        public string TargetMapDifficultyId { get; set; } = null!;

        [JsonProperty("xpAwarded")]
        public int XpAwarded { get; set; }

        [JsonProperty("itemAwardedId")]
        public string ItemAwardedId { get; set; } = null!;

        protected override void CategorySetup(CategoryUtils categoryHelper) => Category = categoryHelper.ReloadedCategoryToCategory(CategoryCodeStr);
    }

}
