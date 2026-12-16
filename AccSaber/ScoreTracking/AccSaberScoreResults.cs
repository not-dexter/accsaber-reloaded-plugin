using AccSaber.Models.ScoreModels;

namespace AccSaber.ScoreTracking
{
    internal record AccSaberScoreResults(AccSaberScore Score, bool PreviousScoreBeaten, bool ScoreSuccessfullySubmitted)
    {
    }
}
