using System.Collections.Generic;

namespace AccSaber.ScoreTracking
{
    internal interface IReplayEncoder
    {
        byte[] Encode(List<ReplayFrame> frames, bool leftHanded, byte[] hsvConfig);
    }
}
