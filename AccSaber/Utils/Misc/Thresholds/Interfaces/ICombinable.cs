namespace AccSaber.Utils.Misc.Thresholds.Interfaces
{
    public interface ICombinable
    {
        bool Combine(bool incoming, bool? current = null);
    }
}
