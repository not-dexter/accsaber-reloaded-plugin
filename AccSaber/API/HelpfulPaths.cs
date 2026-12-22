namespace AccSaber.API
{
    /// <summary>
    /// Collection of constant API path templates used to communicate with the AccSaber Reloaded web API.
    /// </summary>
    /// <remarks>
    /// Each string is either a full URL or a format string (use <see cref="string.Format(string, object[])"/>)
    /// where placeholders like "{0}", "{1}" represent parameters documented per constant.
    /// Docs: https://api.accsaberreloaded.com/v1/docs
    /// </remarks>
    public static class HelpfulPaths
    {
        // Category ID: b0000000-0000-0000-0000-000000000003 for Tech, 2 = Standard, 1 = True, 5 = overall.
        // Examples:
        // Score endpoint example: https://api.accsaber.com/v1/users/76561198306905129/scores/by-hash/2a579bb1a3efa58af7640f9663c972ee84fea44a?difficulty=EXPERT&characteristic=Standard
        // Diff endpoint example: https://api.accsaber.com/v1/maps/hash/2A579BB1A3EFA58AF7640F9663C972EE84FEA44A?difficulty=EXPERT
        // Page example: https://api.accsaber.com/v1/maps/difficulties/6af8724c-4cbd-4b8e-90c2-34b34a0a5d73/scores?page=0&size=10
        // Player example: https://api.accsaber.com/v1/users/76561198306905129?statistics=true
        // Milestone example: https://api.accsaber.com/v1/users/76561198306905129/milestones?page=0&size=10

        public const string APAPI_DOMAIN = "api.accsaber.com";

        /// <summary>
        /// Base API URL for AccSaber Reloaded (version 1).
        /// </summary>
        public const string APAPI = "https://" + APAPI_DOMAIN + "/v1/";

        /// <summary>
        /// Health check endpoint (no parameters).
        /// </summary>
        public const string APAPI_TEST = APAPI + "health/ping"; // no params

        /// <summary>
        /// Retrieves all map difficulties (no parameters).
        /// </summary>
        public const string APAPI_DIFFS = APAPI + "maps/difficulties/all"; // no params

        /// <summary>
        /// Retrieves all valid modifiers.
        /// </summary>
        public const string APAPI_MODS = APAPI + "modifiers"; // no params

        public const string APAPI_PLAYLIST = APAPI + "playlists/{0}"; // category (true_acc, standard_acc, tech_acc, overall)

        public const string APAPI_PLAYLIST_MISSING = APAPI + "playlists/missing/{0}/{1}"; // user_id, category (true_acc, standard_acc, tech_acc, overall)

        public const string APAPI_PLAYLIST_THRESHOLD = APAPI + "users/{0}/maps-above-ap?apMin={1}"; // user_id, ap threshold

        public const string APAPI_PLAYLIST_SNIPE = APAPI + "playlists/snipe/{0}/{1}/{2}/{3}"; // sniper_user_id, target_user_id, size (0 = unlimited), category (true_acc, standard_acc, tech_acc, overall)

        public const string APAPI_BATCHES = APAPI + "batches?page={0}&size={1}"; // page (zero indexed), count

        /// <summary>
        /// Retrieves paged list of maps.
        /// </summary>
        /// <remarks>
        /// Format parameters: page (zero-indexed), size (count).
        /// Example: <c>string.Format(APAPI_MAPS, page, size)</c>
        /// </remarks>
        public const string APAPI_MAPS = APAPI + "maps?page={0}&size={1}"; // page (zero indexed), count

        public const string APAPI_DIFF = APAPI + "maps/difficulties?status={0}&page={1}&size={2}"; // status (QUEUE, QUALIFIED, RANK), page (zero indexed), size

        public const string APAPI_DIFF_ID = APAPI + "maps/difficulties/{0}"; // diffId

        /// <summary>
        /// Retrieves a user's profile by ID.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, includeStatistics (true/false).
        /// Example: <c>string.Format(APAPI_PLAYERID, userId, true)</c>
        /// </remarks>
        public const string APAPI_PLAYERID = APAPI + "users/{0}?statistics={1}"; // user_id, true or false for whether to include statistics in the response

        /// <summary>
        /// Retrieves a user's statistics filtered by category.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, category (overall, true_acc, standard_acc, tech_acc).
        /// </remarks>
        public const string APAPI_PLAYERID_CATEGORY = APAPI + "users/{0}/statistics?category={1}"; // user_id, category (overall, true_acc, standard_acc, tech_acc)

        /// <summary>
        /// Retrieves statistics differences for a user in a given category.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, category (overall, true_acc, standard_acc, tech_acc).
        /// </remarks>
        public const string APAPI_PLAYER_STATDIFF = APAPI + "users/{0}/stats-diff?category={1}"; // user_id, category (overall, true_acc, standard_acc, tech_acc)

        /// <summary>
        /// Retrieves all statistics differences for a user across all categories.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id.
        /// Example: <c>string.Format(APAPI_PLAYER_STATDIFF_ALL, userId)</c>
        /// </remarks>
        public const string APAPI_PLAYER_STATDIFF_ALL = APAPI + "users/{0}/stats-diff/all"; // user_id

        /// <summary>
        /// Retrieves a specific score by map hash for a user.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, hash, difficulty (IN CAPS). Characteristic is set to Standard.
        /// </remarks>
        public const string APAPI_SCORE = APAPI + "users/{0}/scores/by-hash/{1}?difficulty={2}&characteristic=Standard"; // user_id, hash, difficulty IN CAPS

        /// <summary>
        /// Retrieves paged scores for a user.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, page (zero-indexed), count.
        /// </remarks>
        public const string APAPI_SCORES = APAPI + "users/{0}/scores?page={1}&size={2}"; // user_id, page (zero indexed), count

        /// <summary>
        /// Retrieves a user's scores filtered by categoryId.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, category_id, page (zero-indexed), count.
        /// </remarks>
        public const string APAPI_CATEGORY_SCORES = APAPI + "users/{0}/scores?categoryId={1}&page={2}&size={3}"; // user_id, category_id, page (zero indexed), count

        public const string APAPI_SCORES_ALL = APAPI + "users/{0}/scores/all"; // user_id

        /// <summary>
        /// Retrieves map data by full hash.
        /// </summary>
        /// <remarks>
        /// Format parameters: hash.
        /// </remarks>
        public const string APAPI_HASH = APAPI + "maps/hash/{0}"; // hash

        public const string APAPI_MAP_ID = APAPI + "maps/{0}"; // map_id

        /// <summary>
        /// Retrieves map data by hash filtered to a specific difficulty.
        /// </summary>
        /// <remarks>
        /// Format parameters: hash, difficulty (IN CAPS).
        /// </remarks>
        public const string APAPI_HASH_DIFF = APAPI + "maps/hash/{0}?difficulty={1}"; // hash, difficulty IN CAPS

        /// <summary>
        /// Retrieves leaderboard scores for a difficulty (paged).
        /// </summary>
        /// <remarks>
        /// Format parameters: diff_id, page (zero-indexed), count.
        /// </remarks>
        public const string APAPI_LEADERBOARD_DIFF = APAPI + "maps/difficulties/{0}/scores?page={1}&size={2}"; // diff_id, page (zero indexed), count

        /// <summary>
        /// Retrieves leaderboard scores for a difficulty with a relation filter. Requires authentication.
        /// </summary>
        /// <remarks>
        /// Format parameters: diff_id, relationType, page (zero-indexed), count.
        /// RelationType examples: "outgoing", "incoming".
        /// </remarks>
        public const string APAPI_LEADERBOARD_DIFF_RELATION = APAPI + "maps/difficulties/{0}/scores?relation={1}&page={2}&size={3}"; // [REQUIRES AUTH] diff_id, RelationType, page (zero indexed), count

        /// <summary>
        /// Retrieves leaderboard scores for a difficulty filtered by country.
        /// </summary>
        /// <remarks>
        /// Format parameters: diff_id, country, page (zero-indexed), count.
        /// </remarks>
        public const string APAPI_LEADERBOARD_DIFF_COUNTRY = APAPI + "maps/difficulties/{0}/scores?country={1}&page={2}&size={3}"; // diff_id, country, page (zero indexed), count

        /// <summary>
        /// Retrieves leaderboard of a category (paged).
        /// </summary>
        /// <remarks>
        /// Format parameters: category_id, page (zero-indexed).
        /// </remarks>
        public const string APAPI_LEADERBOARD_CATEGORY = APAPI + "leaderboards/{0}?page={1}&size=5"; // category_id, page

        /// <summary>
        /// Retrieves a user's milestones (paged).
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, page, size.
        /// </remarks>
        public const string APAPI_MILESTONE = APAPI + "users/{0}/milestones?page={1}&size={2}"; // user_id, page, size

        public const string APAPI_MILESTONE_ID = APAPI + "milestones/{0}"; // milestone_id

        /// <summary>
        /// Retrieves milestones a user has completed.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id.
        /// </remarks>
        public const string APAPI_MILESTONE_COMPLETE = APAPI + "users/{0}/milestones/completed"; // user_id

        /// <summary>
        /// Retrieves milestones a user has not completed.
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id.
        /// </remarks>
        public const string APAPI_MILESTONE_INCOMPLETE = APAPI + "users/{0}/milestones/uncompleted"; // user_id

        /// <summary>
        /// Represents the API endpoint URL for retrieving open clan wars with a specified clan ID.
        /// </summary>
        /// <remarks>
        /// params: clanId, page, size
        /// </remarks>
        public const string APAPI_CLAN_WARS = APAPI + "clans/wars?clanId={0}&page={1}&size={2}&open=true"; // clan_id, page, size

        /// <summary>
        /// Get war details for a specific war from a specific player's pov.
        /// </summary>
        /// <remarks>
        /// params: warId, playerId
        /// </remarks>
        public const string APAPI_CLAN_WAR_DETAILS = APAPI + "clans/wars/{0}?as={1}"; // war_id, player_id

        /// <summary>
        /// Gets the participants health data and strike preview for a specific clan war.
        /// </summary>
        /// <remarks>
        /// params: war_id, player_id, page, size
        /// </remarks>
        public const string APAPI_CLAN_WAR_PARTICIPANTS = APAPI + "clans/wars/{0}/participants?as={1}&page={2}&size={3}"; // war_id, player_id, page, size

        /// <summary>
        /// Gets the scores for a specific clan war and difficulty.
        /// </summary>
        /// <remarks>
        /// params: diff_id, war_id, page, size
        /// example url: https://api.accsaber.com/v1/maps/difficulties/6f5caa7e-d799-4fea-82f1-7a60ac8732d3/scores?warId=eb5fc0d5-d0c4-4b1d-a545-f91e2bb6b38c&page=0&size=10
        /// </remarks>
        public const string APAPI_CLAN_WAR_SCORES = APAPI + "maps/difficulties/{0}/scores?warId={1}&page={2}&size={3}"; // diff_id, war_id, page, size

        public const string APAPI_CLAN_MEMBERS = APAPI + "clans/{0}/members?page={1}&size={2}"; // clan_id, page, size

        /// <summary>
        /// Retrieves a users missions.
        /// </summary>
        public const string APAPI_MISSIONS = APAPI + "users/me/missions";

        /// <summary>
        /// Retrieves a users completed missions.
        /// </summary>
        public const string APAPI_MISSIONS_COMPLETED = APAPI + "users/me/missions/completed";

        /// <summary>
        /// Retrieves a users missions from a specified pool.
        /// </summary>
        /// <remarks>
        /// Format parameters: pool.
        /// </remarks>
        public const string APAPI_MISSIONS_POOL = APAPI + "users/me/missions?pool={0}"; // pool

        public const string APAPI_CLAN_MISSIONS = APAPI + "clans/{0}/missions?current=true&page={1}&size={2}"; // clan_id, page, size

        /// <summary>
        /// Retrieves all news entries.
        /// </summary>
        public const string APAPI_NEWS = APAPI + "news"; // no params

        /// <summary>
        /// Retrieves specified news entries.
        /// </summary>
        /// <remarks>
        /// Format parameters: type.
        /// </remarks>
        public const string APAPI_NEWS_TYPE = APAPI + "news?type={0}"; // type

        /// <summary>
        /// Retrieves all campaign entries.
        /// </summary>
        public const string APAPI_CAMPAIGNS_ALL = APAPI + "campaigns?size=1000"; // no params

        /// <summary>
        /// Retrieves specified campaign entries.
        /// /// Format parameters: status
        /// </summary>
        public const string APAPI_CAMPAIGNS = APAPI + "campaigns?status={0}"; // status

        /// <summary>
        /// Retrieves all news entries.
        /// </summary>
        /// <remarks>
        /// Format parameters: status, page, size.
        /// </remarks>
        public const string APAPI_CAMPAIGNS_STATUS = APAPI + "campaigns?status={0}&page={1}&size={2}";

        /// <summary>
        /// Retrieves players active entries.
        /// </summary>
        /// <remarks>
        /// Format parameters: page, size.
        /// </remarks>
        public const string APAPI_CAMPAIGNS_ACTIVE = APAPI + "campaigns/me?page={0}&size={1}";

        /// <summary>
        /// Activates specified campaign.
        /// </summary>
        /// <remarks>
        /// Format parameters: id.
        /// </remarks>
        public const string APAPI_START_CAMPAIGN = APAPI + "campaigns/{0}/start";

        public const string APAPI_CAMPAIGN_TAGS = APAPI + "campaigns/tags";
        /// <summary>
        /// Retrieves specified campaign.
        /// </summary>
        /// <remarks>
        /// Format parameters: campaign_id.
        /// </remarks>
        public const string APAPI_CAMPAIGN = APAPI + "campaigns/{0}"; // campaign_id

        public const string APAPI_CAMPAIGN_PROGRESS = APAPI + "campaigns/{0}/me/progress"; // campaign_id

        /// <summary>
        /// Retrieves all live event entries.
        /// </summary>
        public const string APAPI_EVENTS_LIVE = APAPI + "events?state=live"; // no params

        /// <summary>
        /// Retrieves specified event.
        /// </summary>
        /// <remarks>
        /// Format parameters: event_id.
        /// </remarks>
        public const string APAPI_EVENT = APAPI + "events/{0}"; // event_id

        public const string APAPI_EVENT_MISSIONS_ME = APAPI + "events/{0}/missions/me"; // event_id

        public const string APAPI_EVENT_ME = APAPI + "events/{0}/me"; // event_id

        /// <summary>
        /// Activates specified event.
        /// </summary>
        /// <remarks>
        /// Format parameters: id.
        /// </remarks>
        public const string APAPI_START_EVENT = APAPI + "events/{0}/begin";

        public const string APAPI_CURVE_AP = APAPI + "curves/acc00000-0000-0000-0000-000000000001"; // param entered already

        public const string APAPI_CURVE_WEIGHT = APAPI + "curves/acc00000-0000-0000-0000-000000000002"; // param entered already

        public const string APAPI_PLAYERID_ITEMS_EQUIPPED = APAPI + "users/{0}/items/equipped"; // user_id

        /// <summary>
        /// Retrieves relations for a user with type and direction filters (paged).
        /// </summary>
        /// <remarks>
        /// Format parameters: user_id, RelationType, direction ("outgoing" or "incoming"), page (zero-indexed), size.
        /// </remarks>
        public const string APAPI_RELATIONS = APAPI + "users/{0}/relations?type={1}&direction={2}&page={3}&size={4}";

        /// <summary>
        /// Authenticated endpoint to set (POST) relations for the current authenticated user.
        /// </summary>
        public const string APAPI_AUTH_SET_RELATION = APAPI + "users/me/relations"; // POST endpoint

        /// <summary>
        /// Authenticated endpoint to delete a relation by id for the current authenticated user.
        /// </summary>
        /// <remarks>
        /// Format parameters: relationId
        /// </remarks>
        public const string APAPI_AUTH_DELETE_RELATION = APAPI_AUTH_SET_RELATION + "/{0}"; // DELETE endpoint: relationId

        /// <summary>
        /// Authenticated endpoint to get relations filtered by type (paged) for the current user.
        /// </summary>
        /// <remarks>
        /// Format parameters: RelationType, page (zero-indexed), size.
        /// </remarks>
        public const string APAPI_AUTH_GET_RELATIONS = APAPI_AUTH_SET_RELATION + "?type={0}&page={1}&size={2}"; // RelationType, page (zero indexed), size

        /// <summary>
        /// Authenticated endpoint to get all relations (paged) for the current user.
        /// </summary>
        /// <remarks>
        /// Format parameters: page (zero-indexed), size.
        /// </remarks>
        public const string APAPI_AUTH_GET_RELATIONS_ALL = APAPI_AUTH_SET_RELATION + "?page={0}&size={1}"; // page (zero indexed), size

        /// <summary>
        /// Authenticated endpoint to read user settings by group (e.g., "privacy", "appearance").
        /// </summary>
        /// <remarks>
        /// Format parameters: settings group name.
        /// </remarks>
        public const string APAPI_AUTH_GET_SETTINGS = APAPI + "users/me/settings/{0}"; // group ("privacy", "appearance", etc)

        /// <summary>
        /// Authenticated in-game authentication endpoint (POST).
        /// </summary>
        public const string APAPI_AUTH = APAPI + "auth/ingame"; // POST endpoint

        public const string APAPI_AUTH_END = APAPI + "auth/logout"; // POST endpoint

        internal const string APAPI_SCORE_SUBMIT = APAPI + "submit"; // POST endpoint

        internal const string APAPI_REPLAY = APAPI + "users/me/plays/{0}/replay";

        /// <summary>
        /// WebSocket URL for real-time score updates.
        /// </summary>
        public const string APAPI_WEBSOCKET = "wss://api.accsaberreloaded.com/ws/scores";

        // Unused for now. Could possibly be used for mission completion notifications in the future
        public const string APAPI_MISSIONS_WEBSOCKET = "wss://api.accsaberreloaded.com/ws/missions";

        // Example: https://cdn.beatsaver.com/943e3a95d8fdd12180d7aa8348f9687d7d34c431.zip
        public const string BEATSAVER_DOWNLOAD = "https://cdn.beatsaver.com/{0}.zip"; // hash (lowercase)
    }
}
