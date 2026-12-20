using AccSaber.API;
using AccSaber.Configuration;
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
        private readonly Throttler _mainThrottler;

        public AccSaberAppInstaller(PluginConfig config)
        {
            _config = config;
            _mainThrottler = new Throttler(400, 60);
        }

        public override void InstallBindings()
        {
            Container.BindInstance(_config).AsSingle();
            Container.BindInstance(_mainThrottler).AsSingle();

            Container.Bind<APIHandler>().AsSingle();
            Container.BindInterfacesAndSelfTo<SerializerUtils>().AsSingle();
            Container.BindInterfacesAndSelfTo<SerializationHandler>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccsaberAPI>().AsSingle();
            Container.BindInterfacesAndSelfTo<CategoryUtils>().AsSingle();
            Container.Bind<CalcUtils>().AsSingle();
            Container.Bind<PlayerSocialLife>().AsSingle();
            Container.Bind<ICampaignCounterInfo>().To<AccSaberCampaignCounterInfo>().AsSingle();
            Container.Bind<ILeaderboardCounterInfo>().To<AccSaberLeaderboardCounterInfo>().AsSingle();
            Container.Bind<IScoreCounterStore>().To<AccSaberScoreCounterStore>().AsSingle();

            Container.BindInterfacesAndSelfTo<ScoreSubmissionHandler>().AsSingle();

            Container.Bind<AccSaberManager>().FromSubContainerResolve().ByInstaller<AccSaberMenuInstaller>().AsSingle();
        }
    }
}
