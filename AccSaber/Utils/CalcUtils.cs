using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Counter;
using AccSaber.Models;
using UnityEngine;
using Zenject;

namespace AccSaber.Utils
{
    internal class CalcUtils
    {
        [Inject] private readonly APIHandler api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler throttler = null!;

        public bool TryGetWeightConsts(AccSaberCurve curve, [NotNullWhen(true)] out CalculatorWeights? weights)
        {
            weights = null;
            if (curve.Type.Equals("FORMULA"))
            {
                switch (curve.Formula)
                {
                    case "LOGISTIC_SIGMOID":
                        weights = GetWeightConstsForLogisticSigmoid(curve);
                        return weights is not null;
                }
            }

            return false;
        }

        public CalculatorWeights? GetWeightConstsForLogisticSigmoid(AccSaberCurve curve)
        {
            try
            {
                if (curve.Formula is null || !curve.Formula.Equals("LOGISTIC_SIGMOID"))
                    throw new Exception("Invalid curve formula!");

                if (curve is not null && curve.XName is not null && curve.XVal is not null && curve.YName is not null && curve.YVal is not null && curve.ZName is not null && curve.ZVal is not null)
                {
                    float x1 = float.MinValue, y1 = float.MinValue, k = float.MinValue;
                    IEnumerable<(string name, float val)> vals = [(curve.XName, curve.XVal.Value), (curve.YName, curve.YVal.Value), (curve.ZName, curve.ZVal.Value)];

                    foreach ((string name, float val) val in vals)
                        switch (val.name)
                        {
                            case "x1":
                                x1 = val.val;
                                break;
                            case "y1":
                                y1 = val.val;
                                break;
                            case "k":
                                k = val.val;
                                break;
                        }

                    if (x1 == float.MinValue || y1 == float.MinValue || k == float.MinValue)
                        throw new Exception("Weight values were not all found!");

                    float weight_x0 = -Mathf.Log((1 - y1) / ((y1 * Mathf.Exp(k * x1)) - 1)) / k;
                    float weight_top = 1 + Mathf.Exp(-k * weight_x0);
                    float weight_k = k;

                    return new(weight_top, weight_k, weight_x0);
                }
                else
                    throw new Exception("There was an issue parsing the weighted curve!");
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
                return null;
            }
        }

        public bool TryGetPointCurve(AccSaberCurve curve, [NotNullWhen(true)] out PointCurve? pointCurve)
        {
            pointCurve = null;

            switch (curve.Type)
            {
                case "POINT_LOOKUP":
                    pointCurve = GetPointCurveForWeightLookup(curve);
                    return pointCurve is not null;
            }

            return false;
        }

        public PointCurve? GetPointCurveForWeightLookup(AccSaberCurve curve)
        {
            try
            {
                if (!curve.Type.Equals("POINT_LOOKUP"))
                    throw new Exception("Invalid curve type!");

                if (curve is not null && curve.Points is not null && curve.Scale is not null && curve.Shift is not null)
                {
                    List<Vector2> pointList = curve.Points;
                    float scale = curve.Scale.Value;
                    float shift = curve.Shift.Value;

                    if (pointList[0].x < pointList[1].x)
                        pointList.Reverse();

                    return new(pointList, scale, shift);
                }
                else
                    throw new Exception("There was an issue parsing the ap curve!");
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
                return null;
            }
        }

        public async Task<APCalc> GetAPCalcFromCategory(AccSaberCategory category)
        {
            if (category.ScoreCurve is null || category.WeightCurve is null)
                throw new ArgumentException("Score curve and weight curve must be provided.");

            if (category.ScoreCurve.Points is null)
            {
                category.ScoreCurve = await api.CallAPI_Json<AccSaberCurve>(string.Format(HelpfulPaths.APAPI_CURVE, category.ScoreCurve.Id), throttler)
                    ?? throw new Exception("Failed to fetch score curve!");
            }

            if (!TryGetPointCurve(category.ScoreCurve, out PointCurve? scoreCurve))
            {
                throw new Exception("Failed to get point curve for score curve!");
            }

            if (!TryGetWeightConsts(category.WeightCurve, out CalculatorWeights? weightConsts))
            {
                throw new Exception("Failed to get weight constants for weight curve!");
            }

            return new APCalc(scoreCurve.Value, weightConsts.Value);
        }

        public readonly struct PointCurve
        {
            public readonly List<Vector2> Points;
            public readonly float Scale;
            public readonly float Shift;

            public PointCurve(List<Vector2> points, float scale, float shift)
            {
                Points = points;
                Scale = scale;
                Shift = shift;

                if (Points[0].x < Points[1].x)
                    Points.Reverse();
            }
        }

        public readonly struct CalculatorWeights(float top, float k, float x0)
        {
            public readonly float Top = top;
            public readonly float K = k;
            public readonly float X0 = x0;
        }
    }
}
