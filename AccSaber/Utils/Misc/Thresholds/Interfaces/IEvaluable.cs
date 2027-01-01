using System;

namespace AccSaber.Utils.Misc.Thresholds.Interfaces
{
    public interface IEvaluable<T> : ICombinable, IBound, IOperable, IComparable<T> where T : IComparable
    {
        bool? Evaluate(T value, bool? current = null);
    }
}
