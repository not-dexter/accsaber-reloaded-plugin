using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AccSaber.Consts
{
    internal static class ResourcePaths
    {
        public static Material BORDER_MATERIAL => Resources.FindObjectsOfTypeAll<Material>().Last(x => x.name == "UINoGlowRoundEdge");

        public const char Star = (char)9733;
        public const char Heart = (char)9829;

        #region Image File paths

        public const string RESOURCE_PATH = "AccSaber.Resources";
        public const string LOGO_BORDER = RESOURCE_PATH + ".ACC_Logo_BlackBorder.png";
        public const string ACCSABER = RESOURCE_PATH + ".AccSaber.png";
        public const string COUNTRY = RESOURCE_PATH + ".country.png";
        public const string FRIEND = RESOURCE_PATH + ".friend.png";
        public const string GLOBAL = RESOURCE_PATH + ".global.png";
        public const string INFO_ICON = RESOURCE_PATH + ".InfoIcon.png";
        public const string PIXEL = RESOURCE_PATH + ".Pixel.png";
        public const string PLAYER_ICON = RESOURCE_PATH + ".PlayerIcon.png";
        // public const string SWAP = RESOURCE_PATH + ".swap.png";
        public const string RIVALS = RESOURCE_PATH + ".rivals.png";
        public const string DUEL = RESOURCE_PATH + ".duel.png";
        public const string FOLLOWED = RESOURCE_PATH + ".followed.png";
        public const string RELATIONS = RESOURCE_PATH + ".relations.png";
        public const string TOP_ARROW = RESOURCE_PATH + ".topArrow.png";
        public const string YOU = RESOURCE_PATH + ".you.png";
        // public const string RESOURCE_BLOCK = RESOURCE_PATH + ".block.png";
        public const string GRADIENT = RESOURCE_PATH + ".gradient.png";
        public const string CELL_PIXEL = RESOURCE_PATH + ".rounded.png";
        // public const string RESOURCE_GRADIENT_PANEL = RESOURCE_PATH + ".panelGradient.png";
        public const string GRADIENT_CORNER = RESOURCE_PATH + ".cornerGradient.png";
        // public const string RESOURCE_GRADIENT_HEADER = RESOURCE_PATH + ".headerBG.png";
        public const string DISCORD = RESOURCE_PATH + ".discord.png";
        public const string KOFI = RESOURCE_PATH + ".kofi.png";
        public const string GITHUB = RESOURCE_PATH + ".github.png";
        public const string CHECKMARK = RESOURCE_PATH + ".checkmark.png";
        public const string CAMPAIGN_ALL = RESOURCE_PATH + ".campaignAll.png";
        public const string LOCK = RESOURCE_PATH + ".lock.png";
        public const string COUNT = RESOURCE_PATH + ".123.png";
        public const string TERMINAL = RESOURCE_PATH + ".terminal.png";

        #endregion
        #region BSML File Paths

        public const string MAIN_BSML_PATH = "AccSaber.UI.Views";
        public const string ACC_SABER_LEADERBOARD_VIEW = MAIN_BSML_PATH + ".AccSaberLeaderboardView.bsml";
        public const string ACC_SABER_PANEL_VIEW = MAIN_BSML_PATH + ".AccSaberPanelView.bsml";
        public const string LEADERBOARD_CELL = MAIN_BSML_PATH + ".LeaderboardCell.bsml";
        public const string LEADERBOARD_SCORE_MODAL = MAIN_BSML_PATH + ".LeaderboardScoreModal.bsml";
        public const string LEADERBOARD_USER_MODAL = MAIN_BSML_PATH + ".LeaderboardUserModal.bsml";
        public const string LEADERBOARD_SETTINGS_MODAL = MAIN_BSML_PATH + ".LeaderboardSettingsModal.bsml";

        public const string MENU_BSML_PATH = "AccSaber.UI.MenuButton.Views";
        public const string MILESTONE_MENU_BSML_PATH = MENU_BSML_PATH + ".Milestones";
        public const string ACC_SABER_MENU_VIEW = MENU_BSML_PATH + ".AccSaberMenuView.bsml";
        public const string ACC_SABER_MENU_CELL = MENU_BSML_PATH + ".AccSaberMenuCell.bsml";
        public const string ACC_SABER_MENU_PLAYER_CELL = MENU_BSML_PATH + ".AccSaberMenuPlayerCell.bsml";
        public const string ACC_SABER_PLAYLIST_MODAL = MENU_BSML_PATH + ".AccSaberPlaylistModal.bsml";
        public const string ACC_SABER_PLAYLIST_SETTINGS_MODAL = MENU_BSML_PATH + ".AccSaberPlaylistSettingsModal.bsml";
        public const string ACC_SABER_PLAYLIST_CELL = MENU_BSML_PATH + ".AccSaberPlaylistCell.bsml";
        public const string ACC_SABER_PLAYER_MISSION_SCREEN = MILESTONE_MENU_BSML_PATH + ".AccSaberPlayerMissionView.bsml";
        public const string ACC_SABER_EVENT_MISSION_SCREEN = MILESTONE_MENU_BSML_PATH + ".AccSaberEventMissionView.bsml";
        public const string ACC_SABER_CLAN_MISSION_SCREEN = MILESTONE_MENU_BSML_PATH + ".AccSaberClanMissionView.bsml";
        public const string ACC_SABER_MISSION_CELL = MILESTONE_MENU_BSML_PATH + ".AccSaberMissionCell.bsml";
        public const string ACC_SABER_MILESTONE_VIEW = MILESTONE_MENU_BSML_PATH + ".AccSaberMilestoneView.bsml";
        public const string ACC_SABER_MILESTONE_CELL = MILESTONE_MENU_BSML_PATH + ".AccSaberMilestoneCell.bsml";
        public const string ACC_SABER_NEWS_VIEW = MENU_BSML_PATH + ".AccSaberNewsView.bsml";
        public const string ACC_SABER_NEWS_MODAL = MENU_BSML_PATH + ".AccSaberNewsModal.bsml";
        public const string ACC_SABER_NOTIF_MODAL = MENU_BSML_PATH + ".AccSaberNotificationModal.bsml";

        public const string CAMPAIGN_BSML_PATH = "AccSaber.UI.MenuButton.Campaigns.Views";
        public const string ACC_SABER_CAMPAIGN_VIEW = CAMPAIGN_BSML_PATH + ".AccSaberCampaignView.bsml";
        public const string ACC_SABER_CAMPAIGN_MAP_VIEW = CAMPAIGN_BSML_PATH + ".AccSaberCampaignMapView.bsml";
        public const string ACC_SABER_CAMPAIGN_MAP_CELL = CAMPAIGN_BSML_PATH + ".AccSaberCampaignMapCell.bsml";
        public const string ACC_SABER_CAMPAIGN_SETTINGS_MODAL = CAMPAIGN_BSML_PATH + ".AccSaberCampaignSettingsModal.bsml";
        public const string ACC_SABER_CAMPAIGN_COUNTER_SETTINGS_MODAL = CAMPAIGN_BSML_PATH + ".AccSaberCampaignCounterSettingsModal.bsml";
        public const string ACC_SABER_CAMPAIGN_ZOOM_MODAL = CAMPAIGN_BSML_PATH + ".AccSaberCampaignZoomModal.bsml";

        public const string CLAN_WARS_BSML_PATH = "AccSaber.UI.MenuButton.ClanWars.Views";
        public const string CLAN_WARS_MAIN_VIEW = CLAN_WARS_BSML_PATH + ".AccSaberClanWarsView.bsml";
        public const string CLAN_WARS_FIGHTER_VIEW = CLAN_WARS_BSML_PATH + ".AccSaberClanWarsFighersView.bsml";

        public const string CLAN_WARS_CELL_BSML_PATH = CLAN_WARS_BSML_PATH + ".Cells";
        public const string CLAN_WARS_WAR_CELL = CLAN_WARS_CELL_BSML_PATH + ".WarCell.bsml";
        public const string CLAN_WARS_PLAYER_INFO_CELL = CLAN_WARS_CELL_BSML_PATH + ".PlayerInfoCell.bsml";
        public const string CLAN_WARS_WAR_MAP_CELL = CLAN_WARS_CELL_BSML_PATH + ".WarMapCell.bsml";
        #endregion
        #region Data File Paths

        public const string HOST_NAME = "AccSaber";

        // Note: Once a release is made, if the below consts are changed, extra steps for migration will be needed.
        public const string FOLDER_NAME = "Accsaber";
        public const string PLAYER_SCORE_CACHE_NAME = "PlayerScoreCache";
        public const string MAP_CACHE_NAME = "MapCache";
        public const string MISSION_CACHE_NAME = "MissionCache";
        public const string EVENTS_CACHE_NAME = "EventsCache";

        public static readonly string ACC_SABER_DATA_FOLDER = Path.Combine(Environment.CurrentDirectory, "UserData", FOLDER_NAME);

        public static readonly string HIT_SCORE_VISUALIZER_FOLDER = Path.Combine(Environment.CurrentDirectory, "UserData", "HitScoreVisualizer");

        public static readonly string CUSTOM_SONGS = Path.Combine(Environment.CurrentDirectory, "Beat Saber_Data", "CustomLevels");
        public static readonly string CUSTOM_PLAYLISTS = Path.Combine(Environment.CurrentDirectory, "Playlists");

        public const string CAMPAIGN_COUNTER_FEATURE = "AccSaber.Counter.Features.CampaignCounterInfo.json";
        #endregion
    }
}
