using UnityEngine;

namespace AccSaber.ScoreTracking
{
    internal readonly record struct ReplayFrame(float Time, Pose Left, Pose Right, Pose Head, float JumpDistance, float PlayerHeight);
}
