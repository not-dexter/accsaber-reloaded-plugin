using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace AccSaber.ScoreTracking
{
    internal class ReplayRecorder : ILateTickable
    {
        private const float MaxFramesPerSecond = 144f;

        [Inject] private readonly AudioTimeSyncController audio = null!;
        [Inject] private readonly PlayerTransforms player = null!;
        [Inject] private readonly GameplayCoreSceneSetupData setup = null!;
        [Inject] private readonly IReplayEncoder encoder = null!;
        [InjectOptional] private readonly PlayerHeightDetector? heightDetector = null;
#if V40
        [Inject] private readonly IVariableMovementDataProvider movement = null!;
#else
        [Inject] private readonly BeatmapObjectSpawnController movement = null!;
#endif

        private List<ReplayFrame> frames = null!;
        private float lastTime;
        private bool recording = false;
        private readonly object recordingLock = new();

        public void Start()
        {
            lock (recordingLock)
            {
                frames = [with((int)(audio.songLength * MaxFramesPerSecond))];
                lastTime = float.MinValue;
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

            return Task.Run(() => encoder.Encode(
                frames, setup.playerSpecificSettings.leftHanded, setup.colorScheme, HitScoreVisualizerConfig.ReadSelected()));
        }

        public void LateTick()
        {
            float time = audio.songTime;

#if V41
            if (!recording || audio.state != IAudioTimeSource.State.Playing || time <= lastTime)
#else
            if (!recording || audio.state != AudioTimeSyncController.State.Playing || time <= lastTime)
#endif
                return;

            lock (recordingLock)
            {
                frames.Add(new(
                    time,
                    new(player.leftHandPseudoLocalPos, player.leftHandPseudoLocalRot),
                    new(player.rightHandPseudoLocalPos, player.rightHandPseudoLocalRot),
                    new(player.headPseudoLocalPos, player.headPseudoLocalRot),
                    movement.jumpDistance,
                    heightDetector?.playerHeight ?? setup.playerSpecificSettings.playerHeight));
                lastTime = time;
            }
        }
    }
}
