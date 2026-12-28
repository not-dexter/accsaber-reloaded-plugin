using System;
using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models
{
    [UsedImplicitly]
    internal class AccSaberMapOfTheDay : IModel
    {
        [JsonProperty("day")]
        public DateTime Day { get; set; }

        [JsonProperty("map")]
        public AccSaberDifficulty Map { get; set; } = null!;

        [JsonProperty("players")]
        public int Players { get; set; }

        [JsonProperty("xp")]
        public int Xp { get; set; }

        [JsonProperty("baseXp")]
        public int BaseXp { get; set; }

        [JsonProperty("xpPerPlayer")]
        public int XpPerPlayer { get; set; }

        [JsonProperty("maxXp")]
        public int MaxXp { get; set; }

        [JsonProperty("endsAt")]
        public DateTime EndsAt { get; set; }

        [JsonProperty("finished")]
        public bool Finished { get; set; }
    }
}
