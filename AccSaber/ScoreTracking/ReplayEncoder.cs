using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace AccSaber.ScoreTracking
{
    internal class ReplayEncoder : IReplayEncoder
    {
        private const float Step = 0.0001f;
        private const byte NoHsvConfig = 0;
        private const byte PcHsvConfig = 1;

        private readonly byte[] Header = [0x52, 0x41, 0x43, 0x43, 0x01];

        public byte[] Encode(List<ReplayFrame> frames, bool leftHanded, ColorScheme colorScheme, byte[] hsvConfig)
        {
            using MemoryStream file = new();
            file.Write(Header, 0, Header.Length);

            using (BinaryWriter writer = new(new DeflateStream(file, CompressionLevel.Optimal, leaveOpen: true)))
            {
                writer.Write(frames.Count);
                writer.Write(leftHanded);
                writer.Write(colorScheme.supportsEnvironmentColorBoost);

                foreach (Color color in Colors(colorScheme))
                {
                    writer.Write(color.r);
                    writer.Write(color.g);
                    writer.Write(color.b);
                    writer.Write(color.a);
                }

                using MemoryStream overflow = new();

                foreach (Func<int, float> channel in Channels(frames))
                    writer.Write(Residuals(channel, frames.Count, overflow));

                writer.Write(overflow.ToArray());
                writer.Write(hsvConfig.Length > 0 ? PcHsvConfig : NoHsvConfig);
                writer.Write(hsvConfig);
            }

            return file.ToArray();
        }

        private Color[] Colors(ColorScheme colorScheme) =>
        [
            colorScheme.saberAColor,
            colorScheme.saberBColor,
            colorScheme.obstaclesColor,
            colorScheme.environmentColor0,
            colorScheme.environmentColor1,
            colorScheme.environmentColorW,
            colorScheme.environmentColor0Boost,
            colorScheme.environmentColor1Boost,
            colorScheme.environmentColorWBoost
        ];

        private Func<int, float>[] Channels(List<ReplayFrame> frames) =>
        [
            i => frames[i].Time,
            .. PoseChannels(frames, frame => frame.Left),
            .. PoseChannels(frames, frame => frame.Right),
            .. PoseChannels(frames, frame => frame.Head),
            i => frames[i].JumpDistance,
            i => frames[i].PlayerHeight
        ];

        private Func<int, float>[] PoseChannels(List<ReplayFrame> frames, Func<ReplayFrame, Pose> pose)
        {
            Quaternion[] rotations = ContinuousRotations(frames, pose);

            return
            [
                i => pose(frames[i]).position.x,
                i => pose(frames[i]).position.y,
                i => pose(frames[i]).position.z,
                i => rotations[i].x,
                i => rotations[i].y,
                i => rotations[i].z,
                i => rotations[i].w
            ];
        }

        private Quaternion[] ContinuousRotations(List<ReplayFrame> frames, Func<ReplayFrame, Pose> pose)
        {
            Quaternion[] rotations = new Quaternion[frames.Count];

            for (int i = 0; i < rotations.Length; i++)
            {
                Quaternion rotation = pose(frames[i]).rotation;
                rotations[i] = i > 0 && Quaternion.Dot(rotations[i - 1], rotation) < 0f
                    ? new(-rotation.x, -rotation.y, -rotation.z, -rotation.w)
                    : rotation;
            }

            return rotations;
        }

        private byte[] Residuals(Func<int, float> channel, int count, Stream overflow)
        {
            byte[] residuals = new byte[count];
            int previous = 0, beforePrevious = 0;

            for (int i = 0; i < count; i++)
            {
                int value = Mathf.RoundToInt(channel(i) / Step);
                int residual = value - (i < 2 ? previous : (2 * previous) - beforePrevious);
                int zigzag = (residual << 1) ^ (residual >> 31);

                if ((uint)zigzag < byte.MaxValue)
                {
                    residuals[i] = (byte)zigzag;
                }
                else
                {
                    residuals[i] = byte.MaxValue;
                    overflow.WriteByte((byte)zigzag);
                    overflow.WriteByte((byte)(zigzag >> 8));
                    overflow.WriteByte((byte)(zigzag >> 16));
                }

                beforePrevious = previous;
                previous = value;
            }

            return residuals;
        }
    }
}
