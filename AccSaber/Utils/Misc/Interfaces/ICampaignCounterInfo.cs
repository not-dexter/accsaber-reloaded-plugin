using AccSaber.Models;

namespace AccSaber.Utils.Misc.Interfaces
{
    internal interface ICampaignCounterInfo
    {
        public bool MapStarted { get; set; }
        public bool CampaignSubmission { get; set; }
        public AccSaberCampaignMap? CurrentMap { get; set; }
    }
}
