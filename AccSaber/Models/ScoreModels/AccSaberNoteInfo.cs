using System;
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

        [JsonProperty("cutInfo")]
        public AccSaberNoteCutInfo CutInfo { get; set; }

        [JsonProperty("scoreType")]
        public HitType ScoreType { get; set; }

        [JsonProperty("hand")]
        public HandType Hand { get; set; }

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
                NoteCutDirection.Any => Direction.Any,
                NoteCutDirection.None => Direction.None,
                _ => throw new ArgumentException("Invalid note cut direction")
            };
        }

        public static Row FromNoteLineLayer(NoteLineLayer layer)
        {
            return layer switch
            {
                NoteLineLayer.Base => Row.Bottom,
                NoteLineLayer.Upper => Row.Middle,
                NoteLineLayer.Top => Row.Top,
                _ => throw new ArgumentException("Invalid note line layer")
            };
        }

        private static HitType GetScoreType(ScoringElement scoring)
        {
            if (scoring is GoodCutScoringElement)
                return HitType.Normal;

            if (scoring is MissScoringElement)
                return HitType.Miss;

            if (scoring is BadCutScoringElement)
                return scoring.noteData.gameplayType == NoteData.GameplayType.Bomb ? HitType.Bomb : HitType.BadCut;

            throw new ArgumentException("Invalid scoring element");
        }

        public AccSaberNoteInfo(AccSaberNoteCutInfo? cutInfo = null, float beat = 0f, HitType scoreType = HitType.Normal, HandType hand = HandType.Left, Column posX = Column.FarLeft, Row posY = Row.Bottom, Direction direction = Direction.Down)
        {
            cutInfo ??= new();

            Score = cutInfo.TotalValue;
            MaxScore = cutInfo.MaxValue;
            CutInfo = cutInfo;
            Beat = beat;
            ScoreType = scoreType;
            Hand = hand;
            PosX = posX;
            PosY = posY;
            DirectionNum = direction;
        }

        public AccSaberNoteInfo(AccSaberNoteCutInfo? cutInfo = null, float beat = 0f, byte scoreType = 0, byte hand = 0, byte posX = 0, byte posY = 0, byte direction = 0)
        {
            cutInfo ??= new();

            if (scoreType > 3)
                throw new ArgumentException("ScoreType is out of bounds, must be in the range [0, 3]");
            if (hand > 1)
                throw new ArgumentException("Hand is out of bounds, must be in the range [0, 1]");
            if (posX > 3)
                throw new ArgumentException("PosX is out of bounds, must be in the range [0, 3]");
            if (posY > 2)
                throw new ArgumentException("PosY is out of bounds, must be in the range [0, 2]");
            if (direction > 7)
                throw new ArgumentException("Direction is out of bounds, must be in the range [0, 7]");

            Score = cutInfo.TotalValue;
            MaxScore = cutInfo.MaxValue;
            CutInfo = cutInfo;
            Beat = beat;
            ScoreType = (HitType)scoreType;
            Hand = (HandType)hand;
            PosX = (Column)posX;
            PosY = (Row)posY;
            DirectionNum = (Direction)direction;
        }

        public AccSaberNoteInfo(ScoringElement scoring)
        {
            if (scoring.cutScore < 0 || scoring.maxPossibleCutScore < 0)
                throw new ArgumentException("Scores must be non-negative");

            NoteData data = scoring.noteData;

            Score = (uint)scoring.cutScore;
            MaxScore = (uint)scoring.maxPossibleCutScore;
            CutInfo = new(scoring);

#if NEW_VERSION
            Beat = data.beat;
#else
            Beat = data.time;
#endif

            ScoreType = GetScoreType(scoring);
            Hand = data.colorType == ColorType.ColorA ? HandType.Left : HandType.Right;
            PosX = (Column)data.lineIndex;
            PosY = FromNoteLineLayer(data.noteLineLayer);
            DirectionNum = FromNoteCutDirection(data.cutDirection);

#if DEBUG
            Plugin.Log.Info(JsonConvert.SerializeObject(this));
#endif
        }

        public AccSaberNoteInfo(NoteController nc)
        {
            NoteData data = nc.noteData;

            Score = 0u;
            MaxScore = 0u;
            CutInfo = new();

#if NEW_VERSION
            Beat = data.beat;
#else
            Beat = data.time;
#endif

            ScoreType = HitType.Bomb;
            Hand = data.colorType == ColorType.ColorA ? HandType.Left : HandType.Right;
            PosX = (Column)data.lineIndex;
            PosY = FromNoteLineLayer(data.noteLineLayer);
            DirectionNum = FromNoteCutDirection(data.cutDirection);
        }

        public enum HitType
        {
            Normal, Miss, BadCut, Bomb
        }

        public enum HandType
        {
            Left, Right
        }

        public enum Column
        {
            FarLeft, Left, Right, FarRight
        }

        public enum Row
        {
            Bottom, Middle, Top
        }

        public enum Direction
        {
            Any, Down, DownLeft, Left, UpLeft, Up, UpRight, Right, DownRight, None
        }
    }
}
