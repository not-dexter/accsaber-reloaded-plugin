using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.WarModels
{
    [UsedImplicitly]
    internal class AccSaberClanWarStrikePreview : IWarModel
    {
        [JsonProperty("damage")]
        public float Damage { get; set; }

        [JsonProperty("hitsToBreak")]
        public int HitsToBreak { get; set; }

        [JsonProperty("hitsThisCycle")]
        public long HitsThisCycle { get; set; }

        [JsonProperty("chipsThisCycle")]
        public long ChipsThisCycle { get; set; }

        [JsonProperty("attackerSkill")]
        public float AttackerSkill { get; set; }

        [JsonProperty("victimSkill")]
        public float VictimSkill { get; set; }

        [JsonProperty("disparity")]
        public float Disparity { get; set; }

        [JsonProperty("lastStand")]
        public float LastStand { get; set; }

        [JsonProperty("standingTaken")]
        public float StandingTaken { get; set; }

        [JsonProperty("standingGained")]
        public float StandingGained { get; set; }
    }
}
