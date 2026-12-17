using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.ScoreModels
{
    [UsedImplicitly]
    internal class AccSaberWallHit : IModel
    {
        [JsonProperty("beat")]
        public float Beat { get; set; }

        [JsonProperty("posX")]
        public int PosX { get; set; }

        [JsonProperty("posY")]
        public int PosY { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; }

        public AccSaberWallHit(ObstacleData wall, float songTime)
        {
            Beat = wall.beat;
#if NEW_VERSION
            if (wall.duration > 0f)
                Beat += (songTime - wall.time) / wall.duration * (wall.endBeat - wall.beat);
#endif
            PosX = wall.lineIndex;
            PosY = (int)wall.lineLayer;
            Width = wall.width;
        }
    }
}
