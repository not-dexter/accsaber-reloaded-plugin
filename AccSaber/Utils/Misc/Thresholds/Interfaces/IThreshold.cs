using System;

namespace AccSaber.Utils.Misc.Thresholds.Interfaces
{
    public interface IThreshold<T> : IComparable<T>, IFilterable<T> where T : IComparable
    {
        T Value { get; }
        ComparisonType CompType { get; }
    }
}
