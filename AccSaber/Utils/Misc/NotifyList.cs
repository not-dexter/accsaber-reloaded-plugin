using System;
using System.Collections.Generic;

namespace AccSaber.Utils.Misc
{
    public class NotifyList<T> : List<T>
    {
        public event Action? OnAdd;

        public new void Add(T item)
        {
            base.Add(item);
            OnAdd?.Invoke();
        }

        public new void AddRange(IEnumerable<T> collection)
        {
            base.AddRange(collection);
            OnAdd?.Invoke();
        }
    }
}
