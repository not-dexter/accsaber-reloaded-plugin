using System;
using System.Collections;
using System.Collections.Generic;
using AccSaber.Utils.Misc.Thresholds.Interfaces;

namespace AccSaber.Utils.Misc.Thresholds
{
    public readonly record struct ThresholdGroup<T> : IEnumerable<IFilterable<T>>, IEvaluable<T>, IFilterable<T> where T : IComparable
    {

        public OperatorType Operator { get; init; }

        public IEnumerable<IFilterable<T>> Thresholds { get; init; }

        public bool IsUpperBound { get; init; }

        public bool IsLowerBound { get; init; }

        public ThresholdGroup(OperatorType opType, params IEnumerable<IFilterable<T>> thresholds)
        {
            Operator = opType;
            Thresholds = thresholds;

            bool? upper = null, lower = null;

            foreach (IFilterable<T> filter in thresholds)
            {
                upper = opType.Combine(filter.IsUpperBound, upper);
                lower = opType.Combine(filter.IsLowerBound, lower);
            }

            IsUpperBound = upper ?? false;
            IsLowerBound = lower ?? false;
        }

        public readonly bool Combine(bool incoming, bool? current = null) => Operator.Combine(incoming, current);

        public readonly int CompareTo(T other)
        {
            bool? current = Evaluate(other);

            return current is null ? 0 : current.Value ? -1 : 1;
        }

        public readonly bool? Evaluate(T value, bool? current = null)
        {
            foreach (IFilterable<T> threshold in Thresholds)
            {
                current = Combine(threshold.Filter(value), current);
            }

            return current;
        }

        public bool Filter(T other) => CompareTo(other) <= 0;

        public IEnumerator<IFilterable<T>> GetEnumerator() => Thresholds.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
