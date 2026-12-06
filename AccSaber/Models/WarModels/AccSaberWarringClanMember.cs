using System;
using AccSaber.Models.PlayerModels;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.WarModels
{
    [UsedImplicitly]
    internal class AccSaberWarringClanMember : IWarModel
    {
        [JsonProperty("player")]
        public AccSaberPlayer Player { get; set; } = null!;

        [JsonProperty("clanId")]
        public Guid ClanId { get; set; }

        [JsonProperty("guard")]
        public float Guard { get; set; }
    }
}
