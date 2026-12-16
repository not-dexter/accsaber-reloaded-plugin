using AccSaber.Models;

namespace AccSaber.Utils.Misc.Interfaces
{
    internal interface IMissionCell
    {
        public AccSaberMission Data { get; }

        public void UpdateStatus(string? text);
    }
}
