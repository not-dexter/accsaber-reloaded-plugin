using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Models.Base;
using AccSaber.Models.PlayerModels;
using AccSaber.Models.WarModels;
using AccSaber.Utils.Misc;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace AccSaber.Models
{
    [UsedImplicitly]
    internal class AccSaberClan : IModel
    {
        [JsonProperty("id")]
        public Guid Id { get; set; }

        [JsonProperty("slug")]
        public string Slug { get; set; } = null!;

        [JsonProperty("name")]
        public string Name { get; set; } = null!;

        [JsonProperty("tag")]
        public string Tag { get; set; } = null!;

        [JsonProperty("tagColor")]
        public string TagColor { get; set; } = null!;

        [JsonProperty("primaryColor")]
        public string PrimaryColor { get; set; } = null!;

        [JsonProperty("secondaryColor")]
        public string SecondaryColor { get; set; } = null!;

        [JsonIgnore]
        protected readonly HashSet<AccSaberPlayer> _members = [];

        [JsonIgnore]
        protected readonly AsyncLock _membersLock = new();

        public async Task<IReadOnlyCollection<AccSaberPlayer>> GetMembers(APIHandler api, Throttler throttler)
        {
            if (_members.Count > 0)
                return _members;

            AsyncLock.Releaser locker = await _membersLock.LockAsync();

            using (locker)
            {
                AccSaberPagedContent<AccSaberPlayer>? players = await api.CallAPI_Json<AccSaberPagedContent<AccSaberPlayer>>(
                                    string.Format(HelpfulPaths.APAPI_CLAN_MEMBERS, Id, 0, 50), throttler);

                if (players is null || players.Content is null)
                    return [];

                _members.UnionWith(players.Content);
            }

            return _members;
        }

    }

    [UsedImplicitly]
    internal class AccSaberWarringClan : AccSaberClan
    {
        private static readonly ObjectCacher<Guid, List<AccSaberWarringClanMember>> _warMembers = [];

        public async Task<IReadOnlyCollection<AccSaberWarringClanMember>> GetWarringMembers(Guid warId, string playerId, APIHandler api, Throttler throttler)
        {
            bool isCached = _warMembers.TryGetCachedItem(warId, out List<AccSaberWarringClanMember> warMembers);

            if (isCached)
                warMembers = [.. warMembers.Where(p => p.ClanId == Id)];
            else
                warMembers = [];

            if (warMembers.Count > 0)
                return warMembers;

            AsyncLock.Releaser locker = await _membersLock.LockAsync();

            using (locker)
            {
                AccSaberPagedContent<AccSaberWarringClanMember>? players = await api.CallAPI_Json<AccSaberPagedContent<AccSaberWarringClanMember>>(
                                    string.Format(HelpfulPaths.APAPI_CLAN_WAR_PARTICIPANTS, warId, playerId, 0, 50), throttler);

                if (players is null || players.Content is null)
                    return [];

                IEnumerable<AccSaberWarringClanMember> clanMembers = players.Content.Where(p => p.ClanId == Id);

                if (_members.Count == 0)
                    _members.UnionWith(clanMembers.Select(p => p.Player));

                warMembers.AddRange(clanMembers);

                if (!isCached)
                    _warMembers.CacheItemPermanently(warId, players.Content);
            }

            return warMembers;
        }
    }
}
