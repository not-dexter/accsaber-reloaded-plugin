using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AccSaber.Models.Base;
using AccSaber.Utils;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.ScoreModels
{
    [UsedImplicitly]
    internal class AccSaberScore : IModel
    {
        [JsonProperty("nonce", Required = Required.DisallowNull)]
        internal string Nonce { get; set; } = MiscUtils.GenerateNonce(64);

        [JsonProperty("mapDifficultyId", Required = Required.DisallowNull)]
        public Guid MapDifficultyId { get; set; }

        [JsonProperty("score", Required = Required.DisallowNull)]
        public uint Score { get; set; } = 0;

        [JsonProperty("scoreNoMods", Required = Required.DisallowNull)]
        public uint ScoreNoMods { get; set; } = 0;

        [JsonProperty("maxCombo")]
        public int MaxCombo { get; set; } = 0;

        [JsonProperty("totalNotes")]
        public int TotalNotes { get; set; } = 0;

        [JsonProperty("badCuts")]
        public int BadCuts { get; set; } = 0;

        [JsonProperty("misses")]
        public int Misses { get; set; } = 0;

        [JsonProperty("wallHits")]
        public int WallHits { get; set; } = 0;

        [JsonProperty("bombHits")]
        public int BombHits { get; set; } = 0;

        [JsonProperty("pauses")]
        public int Pauses { get; set; } = 0;

        [JsonProperty("streak115")]
        public int Streak115 { get; set; } = 0;

        [JsonProperty("hmd")]
        public string Headset { get; set; } = null!;

        [JsonProperty("timeSet")]
        public DateTime TimeSet { get; set; }

        [JsonProperty("modifierCodes")]
        public List<string> ModifierCodes { get; set; } = [];

        [JsonProperty("partial")]
        public bool? UncompletedMap { get; set; } = null;

        [JsonProperty("finishedTime")]
        public uint FinishedTime { get; set; }

        [JsonProperty("endType")]
        public EndType End { get; set; }

        [JsonProperty("noteInfo")]
        public List<AccSaberNoteInfo> NoteInfo { get; set; } = [];

        [JsonProperty("wallInfo")]
        public List<AccSaberWallHit> WallInfo { get; set; } = [];

        [JsonProperty("pauseInfo")]
        public List<AccSaberPause> PauseInfo { get; set; } = [];

        [JsonIgnore]
        public int Mistakes => Misses + BadCuts + BombHits + WallHits;

        [JsonIgnore]
        public bool BeatPreviousScore { get; set; } = false;

        [JsonIgnore]
        public Task<byte[]>? Replay { get; set; }

        public enum EndType
        {
            Completed, Restart, Quit, Failed
        }

    }
}
