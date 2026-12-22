using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace AccSaber.ScoreTracking
{
    internal class ReplayRecorder : ILateTickable
    {
        private const float FramesPerSecond = 60f;

        [Inject] private readonly AudioTimeSyncController audio = null!;
        [Inject] private readonly PlayerTransforms player = null!;
        [Inject] private readonly GameplayCoreSceneSetupData setup = null!;

        private List<ReplayFrame> frames = null!;
        private ReplayFrame lastFrame;
        private float startTime, lastTime;
        private bool recording;

        public void Start()
        {
            frames = [with((int)(audio.songLength * FramesPerSecond) + 1)];
            recording = true;
        }

        public void Stop() => recording = false;

        public Task<byte[]> Encode() =>
            Task.Run(() => ReplayEncoder.Encode(frames, startTime, setup.playerSpecificSettings.leftHanded));

        public void LateTick()
        {
            if (!recording || audio.state != AudioTimeSyncController.State.Playing)
                return;

            float time = audio.songTime;
            ReplayFrame frame = new(
                player.leftHandPseudoLocalPos,
                player.leftHandPseudoLocalRot * Vector3.forward,
                player.rightHandPseudoLocalPos,
                player.rightHandPseudoLocalRot * Vector3.forward,
                player.headPseudoLocalPos,
                player.headPseudoLocalRot);

            if (frames.Count == 0)
            {
                startTime = time;
                frames.Add(frame);
            }

            for (float next = NextFrameTime(); next <= time; next = NextFrameTime())
                frames.Add(ReplayFrame.Lerp(lastFrame, frame, (next - lastTime) / (time - lastTime)));

            lastFrame = frame;
            lastTime = time;
        }

        private float NextFrameTime() => startTime + (frames.Count / FramesPerSecond);
    }
}
