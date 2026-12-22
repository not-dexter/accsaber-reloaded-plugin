using JetBrains.Annotations;
using Newtonsoft.Json;
using UnityEngine;

namespace AccSaber.Models.ScoreModels
{
    [UsedImplicitly]
    internal class AccSaberNoteCutInfo
    {
        [JsonProperty("preSwingValue")]
        public uint PreSwingValue { get; set; }

        [JsonProperty("preSwingMax")]
        public uint PreSwingMax { get; set; }

        [JsonProperty("accValue")]
        public uint AccValue { get; set; }

        [JsonProperty("accMax")]
        public uint AccMax { get; set; }

        [JsonProperty("postSwingValue")]
        public uint PostSwingValue { get; set; }

        [JsonProperty("postSwingMax")]
        public uint PostSwingMax { get; set; }

        [JsonProperty("offset")]
        public float? Offset { get; set; }

        [JsonProperty("angle")]
        public float? Angle { get; set; }

        [JsonProperty("preSwingAngle")]
        public float? PreSwingAngle { get; set; }

        [JsonProperty("postSwingAngle")]
        public float? PostSwingAngle { get; set; }

        [JsonProperty("timing")]
        public int? Timing { get; set; }

        [JsonProperty("speed")]
        public int? Speed { get; set; }

        [JsonIgnore]
        public uint TotalValue => PreSwingValue + AccValue + PostSwingValue;

        [JsonIgnore]
        public uint MaxValue => PreSwingMax + AccMax + PostSwingMax;

        public AccSaberNoteCutInfo()
        {
            PreSwingValue = 0;
            PreSwingMax = 0;
            AccValue = 0;
            AccMax = 0;
            PostSwingValue = 0;
            PostSwingMax = 0;
        }

        public AccSaberNoteCutInfo(ScoringElement scoring)
        {
            if (scoring is GoodCutScoringElement goodCutScoringElement)
            {
                PreSwingMax = (uint)goodCutScoringElement.cutScoreBuffer.noteScoreDefinition.maxBeforeCutScore;
                PostSwingMax = (uint)goodCutScoringElement.cutScoreBuffer.noteScoreDefinition.maxAfterCutScore;
                AccMax = (uint)goodCutScoringElement.cutScoreBuffer.noteScoreDefinition.maxCenterDistanceCutScore;

                PreSwingValue = (uint)goodCutScoringElement.cutScoreBuffer.beforeCutScore;
                PostSwingValue = (uint)goodCutScoringElement.cutScoreBuffer.afterCutScore;
                AccValue = (uint)goodCutScoringElement.cutScoreBuffer.centerDistanceCutScore;

                NoteCutInfo cut = goodCutScoringElement.cutScoreBuffer.noteCutInfo;
                Offset = OffsetFromCenter(cut) * 1000f;
                Angle = cut.cutDirDeviation;
                PreSwingAngle = goodCutScoringElement.cutScoreBuffer.beforeCutSwingRating * SaberSwingRating.kBeforeCutAngleFor1Rating;
                PostSwingAngle = goodCutScoringElement.cutScoreBuffer.afterCutSwingRating * SaberSwingRating.kAfterCutAngleFor1Rating;
                Timing = Mathf.RoundToInt(cut.timeDeviation * 1000f);
                Speed = Mathf.RoundToInt(cut.saberSpeed * 100f);
            }
            else
            {
                ScoreModel.NoteScoreDefinition maxVals = ScoreModel.GetNoteScoreDefinition(scoring.noteData.scoringType);
                PreSwingMax = (uint)maxVals.maxBeforeCutScore;
                PostSwingMax = (uint)maxVals.maxAfterCutScore;
                AccMax = (uint)maxVals.maxCenterDistanceCutScore;

                PreSwingValue = 0;
                PostSwingValue = 0;
                AccValue = 0;
            }
        }

        internal static float OffsetFromCenter(in NoteCutInfo cut)
        {
            Vector3 rightOfSwing = Vector3.Cross(cut.saberDir, cut.worldRotation * Vector3.forward);
            float distance = Mathf.Sign(Vector3.Dot(cut.cutPoint - cut.notePosition, cut.cutNormal)) * cut.cutDistanceToCenter;
            return Vector3.Dot(cut.cutNormal, rightOfSwing) < 0f ? -distance : distance;
        }
    }
}
