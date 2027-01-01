using System;

namespace AccSaber.Utils.Misc.Thresholds.Interfaces
{
    public interface IFilterable<T> : IBound where T : IComparable
    {
        bool Filter(T other);
    }
}
