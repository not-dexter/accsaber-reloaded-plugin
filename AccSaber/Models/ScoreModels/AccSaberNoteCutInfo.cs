using JetBrains.Annotations;
using Newtonsoft.Json;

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
    }
}
