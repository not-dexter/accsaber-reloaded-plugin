using AccSaber.Models.Base;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models.ScoreModels
{
    [UsedImplicitly]
    internal class AccSaberNoteInfo : IModel
    {
        [JsonProperty("score")]
        public uint Score { get; set; }

        [JsonProperty("maxScore")]
        public uint MaxScore { get; set; }

        [JsonProperty("beat")]
        public float Beat { get; set; }

        [JsonProperty("posX")]
        public Column PosX { get; set; }

        [JsonProperty("posY")]
        public Row PosY { get; set; }

        [JsonProperty("direction")]
        public Direction DirectionNum { get; set; }

        public static Direction FromNoteCutDirection(NoteCutDirection direction)
        {
            return direction switch
            {
                NoteCutDirection.Down => Direction.Down,
                NoteCutDirection.DownLeft => Direction.DownLeft,
                NoteCutDirection.Left => Direction.Left,
                NoteCutDirection.UpLeft => Direction.UpLeft,
                NoteCutDirection.Up => Direction.Up,
                NoteCutDirection.UpRight => Direction.UpRight,
                NoteCutDirection.Right => Direction.Right,
                NoteCutDirection.DownRight => Direction.DownRight,
                _ => throw new System.ArgumentException("Invalid note cut direction")
            };
        }

        public static Row FromNoteLineLayer(NoteLineLayer layer)
        {
            return layer switch
            {
                NoteLineLayer.Base => Row.Bottom,
                NoteLineLayer.Upper => Row.Middle,
                NoteLineLayer.Top => Row.Top,
                _ => throw new System.ArgumentException("Invalid note line layer")
            };
        }

        public AccSaberNoteInfo(uint score = 0, uint maxScore = 0, float beat = 0f, Column posX = Column.FarLeft, Row posY = Row.Bottom, Direction direction = Direction.Down)
        {
            Score = score;
            MaxScore = maxScore;
            Beat = beat;
            PosX = posX;
            PosY = posY;
            DirectionNum = direction;
        }

        public AccSaberNoteInfo(uint score = 0, uint maxScore = 0, float beat = 0f, byte posX = 0, byte posY = 0, byte direction = 0)
        {
            if (posX > 3)
                throw new System.ArgumentException("PosX is out of bounds, must be in the range [0, 3]");
            if (posY > 2)
                throw new System.ArgumentException("PosY is out of bounds, must be in the range [0, 2]");
            if (direction > 7)
                throw new System.ArgumentException("Direction is out of bounds, must be in the range [0, 7]");

            Score = score;
            MaxScore = maxScore;
            Beat = beat;
            PosX = (Column)(posX + 1);
            PosY = (Row)(posY + 1);
            DirectionNum = (Direction)(direction + 1);
        }

        public AccSaberNoteInfo(ScoringElement scoring)
        {
            if (scoring.cutScore < 0 || scoring.maxPossibleCutScore < 0)
                throw new System.ArgumentException("Scores must be non-negative");

            NoteData data = scoring.noteData;

            Score = (uint)scoring.cutScore;
            MaxScore = (uint)scoring.maxPossibleCutScore;
            Beat = data.beat;
            PosX = (Column)(data.lineIndex + 1);
            PosY = FromNoteLineLayer(data.noteLineLayer);
            DirectionNum = FromNoteCutDirection(data.cutDirection);
        }

        public enum Column
        {
            FarLeft = 1, Left, Right, FarRight
        }

        public enum Row
        {
            Bottom = 1, Middle, Top
        }

        public enum Direction
        {
            Down = 1, DownLeft, Left, UpLeft, Up, UpRight, Right, DownRight
        }
    }
}
