using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AccSaber.Utils.Misc.Thresholds.Interfaces;

namespace AccSaber.Utils.Misc.Thresholds
{
    public class ThresholdList<T> : IEnumerable<IEvaluable<T>>, IEnumerable<IThreshold<T>>, IFilterable<T> where T : IComparable
    {
        private readonly List<IEvaluable<T>> thresholds = [with(2)];
        private readonly ListComparer comparer = new();

        private List<IThreshold<T>> thresholdValues = [];

        public IReadOnlyList<IEvaluable<T>> Thresholds { get; }
        public IReadOnlyList<IThreshold<T>> ThresholdValues { get; private set; } = [];

        public bool IsUpperBound { get; private set; }

        public bool IsLowerBound { get; private set; }

        public T? MaxValue { get; private set; }

        public T? MinValue { get; private set; }

        public int Count => thresholds.Count;

        public ThresholdList()
        {
            Thresholds = thresholds.AsReadOnly();
        }

        public ThresholdList(params IEnumerable<IThreshold<T>> initialThresholds) : this()
        {
            AddRange(initialThresholds);
        }

        public ThresholdList(IEnumerable<IEvaluable<T>> initialThresholds) : this()
        {
            AddRange(initialThresholds);
        }

        public void Add(IThreshold<T> threshold) => Add((IEvaluable<T>)new OperatorThreshold<T>(threshold));

        public void Add(IEvaluable<T> evaluable)
        {
            thresholds.AddSorted(evaluable, comparer);
            OnListChange();
        }

        public void AddRange(IEnumerable<IThreshold<T>> thresholdsToAdd)
        {
            foreach (IThreshold<T> threshold in thresholdsToAdd)
                Add(threshold);
        }

        public void AddRange(IEnumerable<IEvaluable<T>> thresholdsToAdd)
        {
            foreach (IEvaluable<T> threshold in thresholdsToAdd)
                Add(threshold);
        }

        public void Clear()
        {
            thresholds.Clear();
            OnListChange();
        }

        public bool Filter(T item)
        {
            bool? current = null;
            foreach (IEvaluable<T> evals in thresholds)
            {
                current = evals.Evaluate(item, current);
            }

            return current ?? false;
        }

        private void OnListChange()
        {
            IsUpperBound = thresholds.Aggregate<IEvaluable<T>, bool?>(null, (total, current) => current.Combine(current.IsUpperBound, total)) ?? false;
            IsLowerBound = thresholds.Aggregate<IEvaluable<T>, bool?>(null, (total, current) => current.Combine(current.IsLowerBound, total)) ?? false;

            thresholdValues = [.. GetThresholds(thresholds)];
            ThresholdValues = thresholdValues.AsReadOnly();

            MaxValue = thresholdValues.Max(t => t.Value);
            MinValue = thresholdValues.Min(t => t.Value);
        }

        private IEnumerable<IThreshold<T>> GetThresholds(IEnumerable list)
        {
            foreach (object element in list)
            {
                if (element is IThreshold<T> threshold)
                    yield return threshold;

                if (element is IEnumerable list2)
                {
                    IEnumerable<IThreshold<T>> list2Thresholds = GetThresholds(list2);
                    foreach (IThreshold<T> threshold2 in list2Thresholds)
                    {
                        yield return threshold2;
                    }
                }
            }
        }

        IEnumerator<IThreshold<T>> IEnumerable<IThreshold<T>>.GetEnumerator() => thresholdValues.GetEnumerator();

        IEnumerator<IEvaluable<T>> IEnumerable<IEvaluable<T>>.GetEnumerator() => thresholds.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => thresholds.GetEnumerator();

        public IEnumerator<IThreshold<T>> GetEnumerator() => throw new NotImplementedException();

        private class ListComparer : IComparer<IEvaluable<T>>
        {
            public int Compare(IEvaluable<T> x, IEvaluable<T> y) => x.Operator.CompareTo(y.Operator);
        }
    }
}
