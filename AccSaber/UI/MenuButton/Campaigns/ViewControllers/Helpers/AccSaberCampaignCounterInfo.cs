using AccSaber.Models;
using AccSaber.Utils.Misc.Interfaces;

namespace AccSaber.UI.MenuButton.Campaigns.ViewControllers.Helpers
{
    internal sealed class AccSaberCampaignCounterInfo : ICampaignCounterInfo
    {
        public bool MapStarted { get; set; } = false;
        public bool CampaignSubmission { get; set; } = false;

        public AccSaberCampaignMap? CurrentMap { get; set; }
    }
}
