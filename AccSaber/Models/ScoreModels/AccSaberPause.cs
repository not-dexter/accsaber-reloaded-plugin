using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.ScoreModels
{
    [UsedImplicitly]
    internal class AccSaberPause : IModel
    {
        [JsonProperty("time")]
        public float Time { get; set; }

        [JsonProperty("duration")]
        public float Duration { get; set; }

        public AccSaberPause(float songTime, float duration)
        {
            Time = songTime;
            Duration = duration;
        }
    }
}
