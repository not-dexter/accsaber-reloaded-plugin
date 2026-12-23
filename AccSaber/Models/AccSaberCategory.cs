using System;
using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;
using static AccSaber.Utils.CategoryUtils;

namespace AccSaber.Models
{
    [UsedImplicitly]
    internal class AccSaberCategory : IModel
    {
        [JsonProperty("code")]
        public string Code { get; set; } = null!;

        [JsonProperty("countForOverall")]
        public bool CountForOverall { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; } = null!;

        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = null!;

        [JsonProperty("scoreCurve")]
        public AccSaberCurve? ScoreCurve { get; set; }

        [JsonProperty("weightCurve")]
        public AccSaberCurve? WeightCurve { get; set; }

        public static implicit operator CategoryId(AccSaberCategory category)
        {
            return new(category.Id, category.Code);
        }
    }
}
