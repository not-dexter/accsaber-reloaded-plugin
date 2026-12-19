using System.Collections.Generic;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.WarModels
{
    [UsedImplicitly]
    internal class AccSaberClanWarDetails : IWarModel
    {
        [JsonProperty("war")]
        public AccSaberClanWar War { get; set; } = null!;

        [JsonProperty("pool")]
        public List<AccSaberClanWarPool> Pool { get; set; } = null!;
    }
}
