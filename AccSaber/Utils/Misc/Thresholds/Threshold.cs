using System;
using AccSaber.Utils.Misc.Thresholds.Interfaces;

namespace AccSaber.Utils.Misc.Thresholds
{
    public record struct Threshold<T>(T Value, ComparisonType CompType) : IThreshold<T> where T : IComparable
    {
        public bool IsUpperBound { get; } = (CompType & ComparisonType.LT) != 0;
        public bool IsLowerBound { get; } = (CompType & ComparisonType.GT) != 0;

        public readonly int CompareTo(T other) => Filter(other) ? -1 : Value.Equals(other) ? 0 : 1;

        public readonly bool Filter(T other) => CompType.Compare(Value, other);

        public override readonly string ToString() => $"{CompType.ToComparisonString()} {Value}";
    }
}
