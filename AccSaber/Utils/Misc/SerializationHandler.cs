using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Consts;
using AccSaber.Models;
using AccSaber.Models.CacheModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Zenject;

namespace AccSaber.Utils.Misc
{
    internal sealed class SerializationHandler
    {
        [Inject(Id = MiscConsts.ModId)] private readonly JsonSerializerSettings serializerSettings = null!;
        [Inject] private readonly APIHandler api = null!;
        [Inject(Id = MiscConsts.ModId)] private readonly Throttler throttler = null!;
        [Inject] private readonly AccsaberAPI accApi = null!;
        [Inject] private readonly CategoryUtils categoryUtils = null!;
        [Inject] private readonly PlayerSocialLife playerInfo = null!;

        private bool invalidateMissions = false;
        private bool invalidateEvents = false;
        private readonly SelectComparer<AccSaberPlayerScore, float> PlayerScoreSorter, APScoreSorter;

        private readonly Dictionary<string, CacheInfo> cacheInfos;

        public IReadOnlyDictionary<string, CacheInfo> CacheInfos => cacheInfos;

        public readonly Task InitTask;
        private readonly object initLock = new();

        public int TotalMaps { get; private set; } = -1;

        private Dictionary<string, AccSaberBasicMap> cachedMaps = null!;
        private Dictionary<Guid, AccSaberBasicDifficulty> cachedDifficulties = null!;

        public IReadOnlyCollection<AccSaberBasicMap> CachedMaps => cachedMaps.Values;
        public IReadOnlyCollection<AccSaberBasicDifficulty> CachedDifficulties => cachedDifficulties.Values;

        private AccSaberSerializedCache<AccSaberPlayerScore> _playerCache = null!;
        private readonly List<AccSaberPlayerScore>[] playerCategoryScores;

        public List<AccSaberPlayerScore> PlayerScores => _playerCache.Content;

        public int PlayerScoreLength
        {
            get => _playerCache.MaxLength;
            set => _playerCache.MaxLength = value;
        }

        public List<AccSaberPlayerScore>[] CategoryPlayerScores => playerCategoryScores;
        public static DateTime LastScoreTime { get; internal set; } = DateTime.MinValue;

        private AccSaberSerializedCache<AccSaberMission>? _missions = null;
        private AccSaberSerializedCache<AccSaberEventMe>? _eventMissions = null;

        private DateTime[] _lastPoolChecked;

        public IReadOnlyList<AccSaberMission>? Missions => _missions?.Content;
        public IReadOnlyList<AccSaberEventMe>? EventMissions => _eventMissions?.Content;

        public AccSaberEventResponse? CurrentEvent { get; private set; }

        public async Task RevalidateMissions(bool forceRefresh = false, MissionPool? pool = null)
        {
            if (_missions is null)
                return;

            bool poolNotNull = pool is not null;

            if (!invalidateMissions && !forceRefresh)
            {
                if (poolNotNull)
                {
                    if (_lastPoolChecked[(int)pool!] > DateTime.UtcNow)
                        return;
                }
                else if (await ValidateMissionCache(_missions))
                    return;
            }

            AccSaberSerializedCache<AccSaberMission> newCache = ((await LoadMissionCache(pool, poolNotNull && !invalidateMissions)) as AccSaberSerializedCache<AccSaberMission>)!;

            if (invalidateMissions)
                invalidateMissions = false;

            _missions.LastUpdated = newCache.LastUpdated;
            _missions.MaxLength = newCache.MaxLength;
            _missions.Content = newCache.Content;
        }

        public async Task RevalidateClanMissions(Guid clanId, bool forceRefresh = false)
        {
            if (_missions is null)
                return;

            if (!invalidateMissions && !forceRefresh && _lastPoolChecked[(int)MissionPool.Clan] > DateTime.UtcNow)
            {
                return;
            }

            AccSaberSerializedCache<AccSaberMission> newCache = ((await LoadMissionCache(MissionPool.Clan, !invalidateMissions)) as AccSaberSerializedCache<AccSaberMission>)!;

            if (invalidateMissions)
                invalidateMissions = false;

            AccSaberPagedContent<AccSaberMission>? missions = await api.CallAPI_Json<AccSaberPagedContent<AccSaberMission>>(
                        string.Format(HelpfulPaths.APAPI_CLAN_MISSIONS, clanId, 0, 10), throttler);

            if (missions is not null && missions.Content is not null)
                newCache.Content.AddRange(missions.Content.Select(m => { m.Personal = false; return m; }));

            _missions.LastUpdated = newCache.LastUpdated;
            _missions.MaxLength = newCache.MaxLength;
            _missions.Content = newCache.Content;
        }

        public void InvalidateMissionCache()
        {
            _missions?.LastUpdated = DateTime.MinValue;
            invalidateMissions = true;
        }

        public async Task RevalidateEvents(bool forceRefresh = false)
        {
            if (_eventMissions is null || (!invalidateEvents && !forceRefresh && await ValidateEventsCache(_eventMissions)))
                return;

            if (invalidateEvents)
                invalidateEvents = false;

            AccSaberSerializedCache<AccSaberEventMe> newCache = ((await LoadEventsCache()) as AccSaberSerializedCache<AccSaberEventMe>)!;

            _eventMissions.ExtraData = newCache.ExtraData;
            _eventMissions.LastUpdated = newCache.LastUpdated;
            _eventMissions.MaxLength = newCache.MaxLength;
            _eventMissions.Content = newCache.Content;
        }

        public void InvalidateEventsCache()
        {
            _eventMissions?.LastUpdated = DateTime.MinValue;
            invalidateEvents = true;
        }

        public SerializationHandler()
        {
            cacheInfos = new(4)
            {
                { ResourcePaths.MAP_CACHE_NAME, new(typeof(AccSaberSerializedCache<AccSaberBasicMap>), ValidateMapCache, LoadMapCache) },
                { ResourcePaths.PLAYER_SCORE_CACHE_NAME, new(typeof(AccSaberSerializedCache<AccSaberPlayerScore>), ValidatePlayerScoreCache, LoadPlayerScoreCache) },
                { ResourcePaths.MISSION_CACHE_NAME, new(typeof(AccSaberSerializedCache<AccSaberMission>), ValidateMissionCache, LoadMissionCache) },
                { ResourcePaths.EVENTS_CACHE_NAME, new(typeof(AccSaberSerializedCache<AccSaberEventMe>), ValidateEventsCache, LoadEventsCache) }
            };

            InitTask = Task.Run(() =>
            {
                lock (initLock)
                    System.Threading.Monitor.Wait(initLock, 30_000); // timeout just to make sure a deadlock will not happen even if something breaks.
            });

            APScoreSorter = new(score => score.AP, new MyFloatComparer(ComparisonType.GT));

            PlayerScoreSorter = new(score => score.WeightedAp, new MyFloatComparer(ComparisonType.GT), APScoreSorter);

            playerCategoryScores = new List<AccSaberPlayerScore>[(int)APCategory.Overall];

            _lastPoolChecked = new DateTime[Enum.GetNames(typeof(MissionPool)).Length];
            for (int i = 0; i < _lastPoolChecked.Length; ++i)
                _lastPoolChecked[i] = DateTime.MinValue;
        }

        internal async void SetCacheData(SerializerUtils serializerUtils)
        {
            try
            {
                void HandleMapCache(AccSaberSerializedCache cache)
                {
                    if (cache is not AccSaberSerializedCache<AccSaberBasicMap> mapCache)
                        return;

                    cachedMaps = [with(mapCache.Content.Select(map => new KeyValuePair<string, AccSaberBasicMap>(map.Hash, map)))];
                    cachedDifficulties = [with(mapCache.Content.SelectMany(map => map.Difficulties)
                        .Select(diff => new KeyValuePair<Guid, AccSaberBasicDifficulty>(diff.DifficultyId, diff)))];

                    if (_playerCache is not null)
                        SetPlayerScoreCache();
                }

                void HandlePlayerScoreCache(AccSaberSerializedCache cache)
                {
                    if (cache is not AccSaberSerializedCache<AccSaberPlayerScore> playerCache)
                        return;

                    _playerCache = playerCache;

                    if (cachedDifficulties is not null)
                        SetPlayerScoreCache();
                }

                void HandleMissionCache(AccSaberSerializedCache cache)
                {
                    if (cache is not AccSaberSerializedCache<AccSaberMission> missionCache)
                        return;

                    _missions = missionCache;
                }

                async Task HandleEventCache(AccSaberSerializedCache cache)
                {
                    if (cache is not AccSaberSerializedCache<AccSaberEventMe> eventCache)
                        return;

                    _eventMissions = eventCache;

                    if (CurrentEvent is null)
                    {
                        if (_eventMissions.ExtraData is not null && _eventMissions.ExtraData.Count > 0 && _eventMissions.ExtraData[0] is JObject obj)
                        {
                            CurrentEvent = obj.ToObject<AccSaberEventResponse>(JsonSerializer.Create(serializerSettings));
                        }

                        if (CurrentEvent is null)
                        {
                            AccSaberEventResponse? maybeCurrentEvent = await LoadCurrentEvent();

                            if (maybeCurrentEvent is not null)
                            {
                                _eventMissions.ExtraData = [maybeCurrentEvent];
                                CurrentEvent = maybeCurrentEvent;
                            }
                        }
                    }
                }

                foreach (AccSaberSerializedCache cache in serializerUtils.Caches)
                {
                    switch (cache.Name)
                    {
                        case ResourcePaths.MAP_CACHE_NAME:
                            HandleMapCache(cache);
                            break;
                        case ResourcePaths.PLAYER_SCORE_CACHE_NAME:
                            HandlePlayerScoreCache(cache);
                            break;
                        case ResourcePaths.MISSION_CACHE_NAME:
                            HandleMissionCache(cache);
                            break;
                        case ResourcePaths.EVENTS_CACHE_NAME:
                            await HandleEventCache(cache);
                            break;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
            }
            finally
            {
                lock (initLock)
                    System.Threading.Monitor.Pulse(initLock);
            }
        }

        private void SetPlayerScoreCache()
        {
            for (int i = 0; i < playerCategoryScores.Length; ++i)
                playerCategoryScores[i] = [];

            float currentWeight = float.MaxValue;
            bool outOfOrder = false;

            foreach (AccSaberPlayerScore score in _playerCache.Content)
            {
                if (!outOfOrder)
                {
                    if (currentWeight > score.WeightedAp)
                        outOfOrder = true;
                    else
                        currentWeight = score.WeightedAp;
                }

                int categoryIndex;

                if (score.Category is null && score.PersonalRank >= 0)
                    continue;

                if (score.PersonalRank < 0)
                {
                    AccSaberBasicDifficulty diff = cachedDifficulties[score.DifficultyId];

                    if (diff.Category is null)
                    {
                        if (score.Category is not null)
                            diff.Category = score.Category;
                        else continue;
                    }

                    categoryIndex = (int)diff.Category!.Value;
                    score.PersonalRank = playerCategoryScores[categoryIndex].Count;

                    score.SetValues(diff, categoryUtils);
                }
                else
                    categoryIndex = (int)score.Category!.Value;

                playerCategoryScores[categoryIndex].Add(score);
            }

            if (outOfOrder)
            {
                for (int i = 0; i < playerCategoryScores.Length; ++i)
                {
                    playerCategoryScores[i].Sort(APScoreSorter);

                    for (int j = 0; j < playerCategoryScores[i].Count; ++j)
                    {
                        playerCategoryScores[i][j].PersonalRank = j;
                        playerCategoryScores[i][j].SetWeight(categoryUtils);
                    }
                }

                _playerCache.Content.Clear();
                _playerCache.Content.AddRange(MiscUtils.MergeSortedLists(PlayerScoreSorter, playerCategoryScores));
            }

        }

        public async Task<AccSaberBasicDifficulty?> GetDiffByIdAsync(Guid id, bool printWarning = false)
        {
            (AccSaberBasicDifficulty? outp, int _) = await GetDiffByIdAsync(id, 0, printWarning);
            return outp;
        }

        public async Task<(AccSaberBasicDifficulty? Diff, int Loads)> GetDiffByIdAsync(Guid id, int loads, bool printWarning = false)
        {
            if (!InitTask.IsCompleted)
                await InitTask;

            if (cachedDifficulties.TryGetValue(id, out AccSaberBasicDifficulty diff))
                return (diff, loads);

            if (printWarning)
                Plugin.Log.Warn($"The map difficulty of id \"{id}\" was not found in cache, manually loading it...");

            AccSaberDifficulty? fullDiff = await api.CallAPI_Json<AccSaberDifficulty>(string.Format(HelpfulPaths.APAPI_DIFF_ID, id), throttler);
            // if an api call happens, then we have reached a different frame, so set load counter to -1 to indicate this.

            if (fullDiff is null)
                return (null, -1);

            await GetMapByMapIdOrSongNameAsync(fullDiff.MapId, fullDiff.SongName);

            return (cachedDifficulties[fullDiff.DifficultyId], -1);
        }

        public AccSaberBasicDifficulty? GetDiffById(Guid id) => cachedDifficulties?.TryGetValue(id, out AccSaberBasicDifficulty? val) ?? false ? val : null;

        public void SetDiffWithId(Guid id, AccSaberBasicDifficulty diff) => cachedDifficulties?[id] = diff;

        public async Task<AccSaberBasicMap?> GetMapByHashAsync(string hash)
        {
            if (!InitTask.IsCompleted)
                await InitTask;

            if (cachedMaps.TryGetValue(hash, out AccSaberBasicMap map))
                return map;

            AccSaberRankedMap? fullMap = await api.CallAPI_Json<AccSaberRankedMap>(string.Format(HelpfulPaths.APAPI_HASH, hash), throttler);

            if (fullMap is null)
                return null;

            cachedMaps[hash] = fullMap;

            foreach (AccSaberBasicDifficulty diff in fullMap.Difficulties)
                cachedDifficulties[diff.DifficultyId] = diff;

            return fullMap;
        }

        public async Task<AccSaberBasicMap?> GetMapByMapIdOrSongNameAsync(Guid id, string songName)
        {
            if (!InitTask.IsCompleted)
                await InitTask;

            AccSaberBasicMap? map = CachedMaps.FirstOrDefault(map => songName.Equals(map.SongName));

            if (map is not null)
                return map;

            AccSaberRankedMap? fullMap = await api.CallAPI_Json<AccSaberRankedMap>(string.Format(HelpfulPaths.APAPI_MAP_ID, id), throttler);

            if (fullMap is null)
                return null;

            cachedMaps[fullMap.Hash] = fullMap;

            foreach (AccSaberBasicDifficulty diff in fullMap.Difficulties)
                cachedDifficulties[diff.DifficultyId] = diff;

            return fullMap;
        }

        public async Task<AccSaberBasicMap?> GetMapByDiffIdAsync(Guid id)
        {
            AccSaberBasicDifficulty? diff = await GetDiffByIdAsync(id);

            if (diff is null)
                return null;

            return await GetMapByHashAsync(diff.Hash);
        }

        public AccSaberBasicMap? GetMapByHash(string hash) => cachedMaps?[hash];

        public bool TryGetMapByHash(string hash, [NotNullWhen(true)] out AccSaberBasicMap? map)
        {
            map = null;
            return cachedMaps?.TryGetValue(hash, out map) ?? false;
        }

        public AccSaberBasicMap? GetMapByDiffId(Guid id)
        {
            AccSaberBasicDifficulty? diff = GetDiffById(id);

            if (diff is null)
                return null;

            return GetMapByHash(diff.Hash);
        }

        public void SetMapWithHash(string hash, AccSaberBasicMap map) => cachedMaps?[hash] = map;

        internal async void OnPlayerScoreUpdated(AccSaberLeaderboardEntry entry)
        {
            if (!InitTask.IsCompleted)
                await InitTask;

            InvalidateMissionCache();
            InvalidateEventsCache();

            int categoryIndex = (int)categoryUtils.ReloadedCategoryIdToCategory(entry.CategoryId);
            List<AccSaberPlayerScore> categoryScores = playerCategoryScores[categoryIndex];

            AccSaberPlayerScore? oldScore = categoryScores.FirstOrDefault(score => score.DifficultyId.Equals(entry.DifficultyId));

            if (oldScore is not null)
            {
                categoryScores.Remove(oldScore);

                if (oldScore.AP > entry.AP)
                    return;
            }

            AccSaberPlayerScore newScore = new(entry, categoryUtils);

            for (int i = 0; i < categoryScores.Count; ++i)
            {
                AccSaberPlayerScore score = categoryScores[i];

                if (score.AP < newScore.AP)
                {
                    newScore.PersonalRank = i;
                    break;
                }
            }

            newScore.SetValues(this, categoryUtils);

            int temp, index;

            if (newScore.PersonalRank == -1 && categoryScores.Last().AP > newScore.AP)
            {
                categoryScores.Add(newScore); // This is a very rare case, as it means the user improved their lowest score but didn't improve it past their second lowest.

                temp = PlayerScores.BinarySearch(newScore, APScoreSorter);
                PlayerScores.Insert(temp < 0 ? ~temp : temp, newScore);

                return;
            }

            if (newScore.PersonalRank == 0)
                index = 0;
            else
            {
                temp = categoryScores.BinarySearch(0, newScore.PersonalRank + 1, newScore, APScoreSorter);
                index = temp < 0 ? ~temp : temp; // We allow positive indexes to be inserted because duplicate ap values are allowed.
            }

            categoryScores.Insert(index, newScore);

            for (int i = index + 1, rank = newScore.PersonalRank + 1; i < categoryScores.Count; ++i)
            {
                categoryScores[i].PersonalRank = rank++;
                categoryScores[i].SetWeight(categoryUtils);
            }

            PlayerScores.Clear();
            PlayerScores.AddRange(MiscUtils.MergeSortedLists(PlayerScoreSorter, playerCategoryScores)); // Since all the weights below the score have changed, resort the scores.
        }

        public async Task<(AccSaberBasicMap map, AccSaberBasicDifficulty diff)?> GetMapWithDifficulty(Guid difficultyId)
        {
            AccSaberBasicDifficulty? diff = await GetDiffByIdAsync(difficultyId);

            if (diff is null)
                return null;

            return (cachedMaps[diff.Hash], diff);
        }

        private async Task<bool> ValidateMapCache(AccSaberSerializedCache cache)
        {
            if (cache is AccSaberSerializedCache<AccSaberBasicMap> mapCache)
            {
                if (cache.MaxLength != mapCache.Content.Count || mapCache.Content.Aggregate(0, (total, map) => map.Difficulties.Count(diff => diff.RankedAt == default)) > cache.MaxLength / 2)
                    return false;
            }

            int mapCount = cache.MaxLength;

            if (TotalMaps > -1)
                return TotalMaps == mapCount;

            AccSaberPagedContent? response = await api.CallAPI_Json<AccSaberPagedContent>(string.Format(HelpfulPaths.APAPI_DIFF, "RANKED", 0, 1), throttler);

            if (response is null)
                return true; // If we don't get a good response from the API, then we can't invalidate it, so might as well use what we have.

            TotalMaps = response.TotalElements;

            return TotalMaps == mapCount;
        }

        private async Task<AccSaberSerializedCache> LoadMapCache()
        {
            List<AccSaberBasicMap> maps = await accApi.LoadAllBasicDiffs();

            return new AccSaberSerializedCache<AccSaberBasicMap>()
            {
                MaxLength = TotalMaps == -1 ? maps.Sum(map => map.Difficulties.Count) : TotalMaps,
                Content = maps
            };
        }

        private async Task<bool> ValidatePlayerScoreCache(AccSaberSerializedCache cache)
        {
            DateTime lastUpdated = cache.LastUpdated;

            await playerInfo.LoadTask;

            AccSaberPagedContent<AccSaberLeaderboardEntry>? response = await api.CallAPI_Json<AccSaberPagedContent<AccSaberLeaderboardEntry>>(
                string.Format(HelpfulPaths.APAPI_SCORES, playerInfo.PlayerID!, 0, 1) + "&sort=timeSet,desc", throttler);

            if (response is null)
                return true; // If we don't get a good response from the API, then we can't invalidate it, so might as well use what we have.

            LastScoreTime = response.Content![0].TimeSet;
            AccSaberSerializedCache<AccSaberPlayerScore>? playerCache = cache as AccSaberSerializedCache<AccSaberPlayerScore>;
            bool valid = lastUpdated >= LastScoreTime && playerCache is not null && playerCache.Content.Count == response.TotalElements;

            if (valid)
            {
                float currentWeightAP = float.MaxValue;
                foreach (AccSaberPlayerScore score in playerCache!.Content)
                {
                    if (score.WeightedAp > currentWeightAP)
                    {
                        valid = false;
                        break;
                    }

                    currentWeightAP = score.WeightedAp;
                }
            }

            invalidateMissions = !valid;
            invalidateEvents = !valid;

            return valid;
        }

        private async Task<AccSaberSerializedCache> LoadPlayerScoreCache()
        {
            List<AccSaberPlayerScore> scores = [.. (await accApi.LoadAllPlayerScores()).Select(score => new AccSaberPlayerScore(score))];

            return new AccSaberSerializedCache<AccSaberPlayerScore>()
            {
                LastUpdated = DateTime.UtcNow,
                MaxLength = scores.Count,
                ExtraData = [new int[3] { 0, 0, 0 }], // Note: The length is based off of the number of categories currently used.
                Content = scores
            };
        }

        private async Task<bool> ValidateMissionCache(AccSaberSerializedCache cache) => cache.LastUpdated > DateTime.UtcNow;

        private async Task<AccSaberSerializedCache> LoadMissionCache() => await LoadMissionCache(null);

        private async Task<AccSaberSerializedCache> LoadMissionCache(MissionPool? pool, bool keepCurrentMissions = false)
        {
            if (keepCurrentMissions && _missions is null)
            {
                Plugin.Log.Warn("Cannot keep current missions when current missions is null.");
                keepCurrentMissions = false;
            }

            bool poolIsNull = pool is null;

            string url = poolIsNull ? HelpfulPaths.APAPI_MISSIONS : string.Format(HelpfulPaths.APAPI_MISSIONS_POOL, pool.ToString().ToLower());

            await playerInfo.LoadTask;

            List<AccSaberMission>? missions = await api.CallAPI_Json<List<AccSaberMission>>(url, throttler);

            if (missions is null)
                return keepCurrentMissions ?
                    _missions! :
                    new AccSaberSerializedCache<AccSaberMission>()
                    {
                        LastUpdated = DateTime.MinValue
                    };

            if (poolIsNull || pool == MissionPool.Daily)
            {
                AccSaberMapOfTheDay? motd = await api.CallAPI_Json<AccSaberMapOfTheDay>(HelpfulPaths.APAPI_MOTD, throttler);

                if (motd is not null)
                    missions.Add(new AccSaberMission(motd));
            }

            if (keepCurrentMissions)
                missions.AddRange(_missions!.Content.Where(mission => mission.MissionPool != pool));

            DateTime now = DateTime.UtcNow;
            for (int i = missions.Count - 1; i >= 0; --i)
                if (missions[i].ExpiresAt < now)
                {
                    Plugin.Log.Debug("There is a mission that has expired!");
                    missions.RemoveAt(i);
                }

            DateTime lastUpdated = missions.Aggregate(DateTime.MaxValue, (total, current) => MiscUtils.Min(total, current.ExpiresAt));

            if (pool is null)
            {
                _lastPoolChecked[(int)MissionPool.Daily] = lastUpdated;
                _lastPoolChecked[(int)MissionPool.Weekly] = lastUpdated;
                _lastPoolChecked[(int)MissionPool.Event] = lastUpdated;
                _lastPoolChecked[(int)MissionPool.Community] = lastUpdated;
            }
            else
            {
                _lastPoolChecked[(int)pool] = lastUpdated;
            }

            return new AccSaberSerializedCache<AccSaberMission>()
            {
                LastUpdated = lastUpdated,
                MaxLength = missions.Count,
                Content = missions
            };
        }

        private async Task<bool> ValidateEventsCache(AccSaberSerializedCache cache) => cache.LastUpdated > DateTime.UtcNow;

        private async Task<AccSaberSerializedCache> LoadEventsCache()
        {
            AccSaberEventResponse? currentEvent = await LoadCurrentEvent();

            if (currentEvent is null)
                goto ExitBad;

            await playerInfo.LoadTask;

            string call = string.Format(HelpfulPaths.APAPI_EVENT_MISSIONS_ME, currentEvent.Event.Id);

            List<AccSaberEventMe>? eventMissions = await api.CallAPI_Json<List<AccSaberEventMe>>(call, throttler);

            if (eventMissions is null)
                goto ExitBad;

            DateTime now = DateTime.UtcNow;
            for (int i = eventMissions.Count - 1; i >= 0; --i)
                if (eventMissions[i].Mission.CompletableUntil < now && !eventMissions[i].Mission.EndsWithWeek)
                {
                    Plugin.Log.Critical("There is a bug with the events/missions/me endpoint! Please report this on Discord.");
                    Plugin.Log.Debug($"Mission completable until: {eventMissions[i].Mission.CompletableUntil}, mission ID: {eventMissions[i].Mission.Id}");
                    eventMissions.RemoveAt(i);
                }

            return new AccSaberSerializedCache<AccSaberEventMe>()
            {
                ExtraData = [currentEvent],
                LastUpdated = eventMissions.Aggregate(DateTime.MaxValue, (total, current) => MiscUtils.Min(total, current.Mission.CompletableUntil)),
                MaxLength = eventMissions.Count,
                Content = eventMissions
            };
        ExitBad:
            return new AccSaberSerializedCache<AccSaberEventMe>()
            {
                LastUpdated = DateTime.MinValue
            };
        }

        private async Task<AccSaberEventResponse?> LoadCurrentEvent()
        {
            List<AccSaberEvent>? liveEvents = await api.CallAPI_Json<List<AccSaberEvent>>(HelpfulPaths.APAPI_EVENTS_LIVE, throttler);

            if (liveEvents is null || liveEvents.Count == 0)
            {
                Plugin.Log.Warn("There are no live events currently.");
                return null;
            }

            AccSaberEvent currentEvent = liveEvents.Aggregate(MiscUtils.Min);

            CurrentEvent = await api.CallAPI_Json<AccSaberEventResponse>(string.Format(HelpfulPaths.APAPI_EVENT, currentEvent.Id), throttler);

            if (CurrentEvent is null)
                Plugin.Log.Warn("There are no event missions currently.");

            return CurrentEvent;
        }

        public record struct CacheInfo(
            Type CacheType,
            Func<AccSaberSerializedCache, Task<bool>> Validate,
            Func<Task<AccSaberSerializedCache>>? Load);
    }
}
