namespace AccSaber.Utils.Abstract
{
    internal abstract class OneSourceCell<T> : Safety.SafeNotifyPropertyChanged
    {
        public T Source { get; }

        public OneSourceCell(T source)
        {
            Source = source;
        }
    }
}
