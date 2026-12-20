using System;
using System.Collections.Generic;
using UnityEngine;
using static AccSaber.Utils.CalcUtils;

namespace AccSaber.Counter
{
    /// <summary>Loads AccSaber scoring curves and calculates performance points and accuracy weights.</summary>
    internal class APCalc
    {
        private List<Vector2> PointList = null!;
        private float scale, shift;

        private float weight_x0, weight_k, weight_top;

        /// <summary>Starts loading the scoring and weighting curves from the API.</summary>
        public APCalc(PointCurve curve, CalculatorWeights weightCurve)
        {
            weight_x0 = weightCurve.X0;
            weight_k = weightCurve.K;
            weight_top = weightCurve.Top;

            PointList = curve.Points;
            scale = curve.Scale;
            shift = curve.Shift;
        }

        /// <summary>Calculates performance points for an accuracy and map complexity.</summary>
        public float GetAp(float acc, float complexity) => GetCurve(acc) * (complexity - shift) * scale;

        /// <summary>Converts deflated performance points back to accuracy, optionally rounded as a percentage.</summary>
        public float GetAccDeflated(float deflatedPp, float complexity, int precision = -1)
        {
            if (deflatedPp > GetAp(1.0f, complexity)) return precision < 0 ? 1.0f : 100.0f;
            float outp = InvertCurve(deflatedPp / (complexity - shift) * scale);
            return precision < 0 ? outp : (float)Math.Round(outp * 100.0f, precision);
        }

        /// <summary>Returns the leaderboard weight for a zero-based score rank.</summary>
        public float GetWeight(int rank)
        { // rank is zero-indexed, meaning a player's top play is rank 0
            float bottom = 1 + Mathf.Exp(weight_k * (rank - weight_x0));
            return weight_top / bottom;
        }

        /// <summary>Evaluates the loaded scoring curve at the given accuracy.</summary>
        public float GetCurve(float acc) => GetCurve(acc, PointList);

        /// <summary>Finds the accuracy corresponding to an output on the loaded scoring curve.</summary>
        public float InvertCurve(double curveOutput) => GetInvertCurve(curveOutput, PointList);

        /// <summary>Linearly interpolates a scoring curve at the requested accuracy.</summary>
        public static float GetCurve(float acc, List<Vector2> curve)
        {
            int i = 1;
            while (i < curve.Count && curve[i].x > acc) i++;
            double middle_dis = (acc - curve[i - 1].x) / (curve[i].x - curve[i - 1].x);
            return (float)(curve[i - 1].y + (middle_dis * (curve[i].y - curve[i - 1].y)));
        }

        /// <summary>Linearly interpolates the inverse of a scoring curve at the requested output.</summary>
        public static float GetInvertCurve(double curveOutput, List<Vector2> curve)
        {
            int i = 1;
            while (i < curve.Count && curve[i].y > curveOutput) i++;
            double middle_dis = (curveOutput - curve[i - 1].y) / (curve[i].y - curve[i - 1].y);
            return (float)(curve[i - 1].x + (middle_dis * (curve[i].x - curve[i - 1].x)));
        }

    }
}
