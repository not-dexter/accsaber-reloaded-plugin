using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CompressionLevel = System.IO.Compression.CompressionLevel;

namespace AccSaber.ScoreTracking
{
    internal static class ReplayEncoder
    {
        private const float HandleStep = 0.006f;
        private const float BladeStep = 0.005f;
        private const float HeadStep = 0.01f;
        private const float RotationStep = 0.01f;

        private static readonly byte[] Header = [(byte)'A', (byte)'C', (byte)'R', 1];

        public static byte[] Encode(List<ReplayFrame> frames, float startTime, bool leftHanded)
        {
            using MemoryStream file = new();
            file.Write(Header, 0, Header.Length);

            using (BinaryWriter writer = new(new DeflateStream(file, CompressionLevel.Optimal, leaveOpen: true)))
            {
                writer.Write(frames.Count);
                writer.Write(startTime);
                writer.Write(leftHanded);

                using MemoryStream overflow = new();

                foreach (Func<int, float> channel in Channels(frames, ContinuousRotations(frames)))
                    writer.Write(Residuals(channel, frames.Count, overflow));

                writer.Write(overflow.ToArray());
            }

            return file.ToArray();
        }

        private static Func<int, float>[] Channels(List<ReplayFrame> frames, Quaternion[] rotations) =>
        [
            i => frames[i].LeftHandle.x / HandleStep,
            i => frames[i].LeftHandle.y / HandleStep,
            i => frames[i].LeftHandle.z / HandleStep,
            i => Project(frames[i].LeftBlade).x / BladeStep,
            i => Project(frames[i].LeftBlade).y / BladeStep,
            i => frames[i].RightHandle.x / HandleStep,
            i => frames[i].RightHandle.y / HandleStep,
            i => frames[i].RightHandle.z / HandleStep,
            i => Project(frames[i].RightBlade).x / BladeStep,
            i => Project(frames[i].RightBlade).y / BladeStep,
            i => frames[i].Head.x / HeadStep,
            i => frames[i].Head.y / HeadStep,
            i => frames[i].Head.z / HeadStep,
            i => rotations[i].x / RotationStep,
            i => rotations[i].y / RotationStep,
            i => rotations[i].z / RotationStep,
            i => rotations[i].w / RotationStep
        ];

        private static Vector2 Project(Vector3 blade) => new Vector2(blade.x, blade.y) / Mathf.Max(0.02f, 1f + blade.z);

        private static Quaternion[] ContinuousRotations(List<ReplayFrame> frames)
        {
            Quaternion[] rotations = new Quaternion[frames.Count];

            for (int i = 0; i < rotations.Length; i++)
            {
                Quaternion rotation = frames[i].HeadRotation;
                rotations[i] = i > 0 && Quaternion.Dot(rotations[i - 1], rotation) < 0f
                    ? new(-rotation.x, -rotation.y, -rotation.z, -rotation.w)
                    : rotation;
            }

            return rotations;
        }

        private static byte[] Residuals(Func<int, float> channel, int count, Stream overflow)
        {
            byte[] residuals = new byte[count];
            int previous = 0, beforePrevious = 0;

            for (int i = 0; i < count; i++)
            {
                int value = Mathf.RoundToInt(channel(i));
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
