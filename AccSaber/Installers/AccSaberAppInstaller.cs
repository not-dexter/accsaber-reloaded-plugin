using AccSaber.API;
using AccSaber.Configuration;
using AccSaber.Counter;
using AccSaber.Managers;
using AccSaber.Managers.Helpers;
using AccSaber.ScoreTracking;
using AccSaber.UI.MenuButton.Campaigns.ViewControllers.Helpers;
using AccSaber.UI.ViewControllers.Helpers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Misc.Interfaces;
using Zenject;

namespace AccSaber.Installers
{
    internal sealed class AccSaberAppInstaller : Installer
    {
        private readonly PluginConfig _config;

        public AccSaberAppInstaller(PluginConfig config)
        {
            _config = config;
        }

        public override void InstallBindings()
        {
            Container.BindInstance(_config).AsSingle();

            Container.Bind<APIHandler>().AsSingle();
            Container.BindInterfacesAndSelfTo<SerializerUtils>().AsSingle();
            Container.BindInterfacesAndSelfTo<SerializationHandler>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccsaberAPI>().AsSingle();
            Container.Bind<PlayerSocialLife>().AsSingle();
            Container.Bind<APCalc>().AsSingle();
            Container.Bind<ICampaignCounterInfo>().To<AccSaberCampaignCounterInfo>().AsSingle();
            Container.Bind<ILeaderboardCounterInfo>().To<AccSaberLeaderboardCounterInfo>().AsSingle();
            Container.Bind<IScoreCounterStore>().To<AccSaberScoreCounterStore>().AsSingle();
            Container.Bind<IReplayEncoder>().To<ReplayEncoder>().AsSingle();

            Container.BindInterfacesAndSelfTo<ScoreSubmissionHandler>().AsSingle();

            Container.Bind<AccSaberManager>().FromSubContainerResolve().ByInstaller<AccSaberMenuInstaller>().AsSingle();
        }
    }
}
