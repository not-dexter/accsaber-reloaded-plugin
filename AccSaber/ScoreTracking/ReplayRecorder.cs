using System.Collections.Generic;
using System.Threading;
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
        [Inject] private readonly IReplayEncoder encoder = null!;

        private List<ReplayFrame> frames = null!;
        private ReplayFrame lastFrame;
        private float startTime, lastTime;
        private bool recording = false;
        private readonly object recordingLock = new();

        public void Start()
        {
            lock (recordingLock)
            {
                frames = [with((int)(audio.songLength * FramesPerSecond) + 1)];
                recording = true;
            }
        }

        public void Stop()
        {
            lock (recordingLock)
            {
                recording = false;
                Monitor.PulseAll(recordingLock);
            }
        }

        public Task<byte[]> Encode()
        {
            lock (recordingLock)
            {
                if (recording)
                    Monitor.Wait(recordingLock);
            }

            return Task.Run(() => encoder.Encode(frames, startTime, setup.playerSpecificSettings.leftHanded));
        }

        public void LateTick()
        {
            if (!recording || audio.state != AudioTimeSyncController.State.Playing)
                return;

            lock (recordingLock)
            {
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
        }

        private float NextFrameTime() => startTime + (frames.Count / FramesPerSecond);
    }
}
