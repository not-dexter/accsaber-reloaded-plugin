using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.UI;
using AccSaber.UI.Cells;
using AccSaber.UI.MenuButton;
using AccSaber.UI.MenuButton.Campaigns;
using AccSaber.UI.MenuButton.Campaigns.ViewControllers;
using AccSaber.UI.MenuButton.ClanWars;
using AccSaber.UI.MenuButton.ClanWars.ViewControllers;
using AccSaber.UI.MenuButton.ViewControllers;
using AccSaber.UI.MenuButton.ViewControllers.Objectives.Milestones;
using AccSaber.UI.MenuButton.ViewControllers.Objectives.Missions;
using AccSaber.UI.ViewControllers;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using AccsaberLeaderboard.UI.BSML_Addons;
using Zenject;
using static AccSaber.UI.MenuButton.Campaigns.ViewControllers.AccSaberCampaignMapViewController;

namespace AccSaber.Installers
{
#pragma warning disable IDE0290
    internal sealed class AccSaberMenuInstaller : Installer
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesTo<PlayerSocialLife>().FromResolve();

            Container.BindInterfacesAndSelfTo<PlaylistUtils>().AsSingle();
            Container.BindExecutionOrder<PlaylistUtils>(-100);

            Container.Bind<MainThreadDispatcher>().FromNewComponentOnNewGameObject().AsSingle();

            Container.BindInterfacesTo<MenuButtonManager>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberPlayerMissionController>().AsSingle();
            Container.Bind<AccSaberEventMissionController>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberClanMissionController>().AsSingle();

            Container.BindInterfacesAndSelfTo<LevelUtils>().AsSingle();

            Container.BindInterfacesAndSelfTo<AccSaberCampaignViewController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberCampaignMapViewController>().AsSingle();
            Container.Bind<AccSaberCampaignSettingsModalController>().AsSingle();
            Container.Bind<AccSaberCampaignCounterSettingsModalController>().AsSingle();
            Container.Bind<AccSaberCampaignZoomModalController>().AsSingle();
            Container.Bind<AccSaberCampaignFlow>().FromNewComponentOnNewGameObject().AsSingle();

            Container.BindInterfacesAndSelfTo<AccSaberClanWarsController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberClanWarFightersController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<AccSaberClanWarsFlow>().FromNewComponentOnNewGameObject().AsSingle();

            Container.Bind<AccSaberNewsViewController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberMenuViewController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberPlaylistModalController>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberPlaylistSettingsModalController>().AsSingle();
            Container.Bind<AccSaberMilestoneViewController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<AccSaberMainFlowCoordinator>().FromNewComponentOnNewGameObject().AsSingle();
            Container.Bind<AccSaberNewsModal>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberNotificationModal>().AsSingle();

            Container.BindInterfacesAndSelfTo<AccSaberStore>().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberManager>().AsSingle();
            Container.BindInterfacesTo<AccSaberCustomLeaderboard>().AsSingle();

            Container.BindExecutionOrder<AccSaberCustomLeaderboard>(1000); // Make accSaber leaderboard bind at the end of the line.

            Container.BindInterfacesAndSelfTo<AccSaberPanelViewController>().FromNewComponentAsViewController().AsSingle();
            Container.BindInterfacesAndSelfTo<AccSaberLeaderboardViewController>().FromNewComponentAsViewController().AsSingle();
            Container.Bind<LeaderboardScoreModalController>().AsSingle();
            Container.BindInterfacesAndSelfTo<LeaderboardUserModalController>().AsSingle();
            Container.BindInterfacesAndSelfTo<LeaderboardSettingsModalController>().AsSingle();

            Container.BindInterfacesAndSelfTo<AddonAdder>().AsSingle();

            Container.BindFactory<AccSaberLeaderboardEntry, LeaderboardEntryDisplay, LeaderboardEntryDisplay.Factory>().AsSingle();
            Container.BindFactory<AccSaberCampaignMap, string, AccSaberCampaignOffsetData, CampaignMapNode, CampaignMapNode.Factory>().AsSingle();
        }
    }
}
