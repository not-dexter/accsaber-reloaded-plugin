using System;
using AccSaber.Utils.Misc.Thresholds.Interfaces;

namespace AccSaber.Utils.Misc.Thresholds
{
    public record struct OperatorThreshold<T>(T Value, ComparisonType CompType, OperatorType Operator) : IThreshold<T>, IEvaluable<T> where T : IComparable
    {
        public bool IsUpperBound { get; } = (CompType & ComparisonType.LT) != 0;
        public bool IsLowerBound { get; } = (CompType & ComparisonType.GT) != 0;

        public OperatorThreshold(IThreshold<T> val, OperatorType operatorType = OperatorType.AND) : this(val.Value, val.CompType, operatorType) { }

        public readonly bool Combine(bool incoming, bool? current = null) => Operator.Combine(incoming, current);

        public readonly int CompareTo(T other) => Filter(other) ? -1 : Value.Equals(other) ? 0 : 1;

        public readonly bool? Evaluate(T value, bool? current = null) => Operator.Evaluate(CompType, value, Value, current);

        public readonly bool Filter(T other) => CompType.Compare(Value, other);

        public override readonly string ToString() => $"{Operator} {CompType.ToComparisonString()} {Value}";
    }
}
