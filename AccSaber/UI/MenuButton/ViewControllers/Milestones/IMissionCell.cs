using AccSaber.Models;

namespace AccSaber.UI.MenuButton.ViewControllers.Milestones
{
    internal interface IMissionCell
    {
        public AccSaberMission Data { get; }

        public void UpdateStatus(string? text);
    }
}
