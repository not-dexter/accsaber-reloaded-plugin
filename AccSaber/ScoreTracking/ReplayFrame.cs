using UnityEngine;

namespace AccSaber.ScoreTracking
{
    internal readonly record struct ReplayFrame(
        Vector3 LeftHandle,
        Vector3 LeftBlade,
        Vector3 RightHandle,
        Vector3 RightBlade,
        Vector3 Head,
        Quaternion HeadRotation)
    {
        public static ReplayFrame Lerp(in ReplayFrame from, in ReplayFrame to, float t) => new(
            Vector3.Lerp(from.LeftHandle, to.LeftHandle, t),
            Vector3.Lerp(from.LeftBlade, to.LeftBlade, t).normalized,
            Vector3.Lerp(from.RightHandle, to.RightHandle, t),
            Vector3.Lerp(from.RightBlade, to.RightBlade, t).normalized,
            Vector3.Lerp(from.Head, to.Head, t),
            Quaternion.Lerp(from.HeadRotation, to.HeadRotation, t));
    }
}
