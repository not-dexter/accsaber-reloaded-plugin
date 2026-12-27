using AccSaber.API;
using AccSaber.Consts;
using AccSaber.Models;
using AccSaber.Models.CacheModels;
using AccSaber.UI.ViewControllers;
using IPA.Utilities;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Zenject;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Safety;
using AccSaber.Configuration;

#if NEW_VERSION
using System.Reflection;
#else
using BeatSaberMarkupLanguage;
#endif

namespace AccSaber.Utils
{
    internal class LevelUtils : IInitializable, IDisposable
    {
        public const string header = "custom_level_";

        private static readonly AsyncLock OpenMapLock = new();
        private static readonly object LoadWaiterLock = new();

        private static readonly Regex FilenameStarRegex = new(@"filename\*=(?<charset>[\w-]+)''(?<name>[^\s;]+)");
        private static readonly Regex FilenameRegex = new(@"(?<=filename="")[^""]+(?="")");

        [Inject] private readonly MainFlowCoordinator _mainFlowCoordinator = null!;
        [Inject] private readonly SoloFreePlayFlowCoordinator _soloCoordinator = null!;
        [Inject] private readonly PlaylistUtils _playlistUtils = null!;
        [Inject] private readonly CategoryUtils _categoryUtils = null!;
        [Inject] private readonly APIHandler _api = null!;
        [Inject(Id = MiscConsts.ModId)] private readonly Throttler _throttler = null!;
        [Inject] private readonly AccsaberAPI _accApi = null!;
        [Inject] private readonly SerializationHandler _serialHandler = null!;
        [Inject] private readonly AccSaberLeaderboardViewController _leaderboardVC = null!;
        [Inject] private readonly MainThreadDispatcher _threadDispatcher = null!;
        [Inject] private readonly PlayerSocialLife _playerInfo = null!;
        [Inject(Id = MiscConsts.ModId)] private readonly PluginConfig _config = null!;

        public event Action<string?>? StatusTextChanged;

        public async void Initialize() => SongCore.Loader.SongsLoadedEvent += LoadWaiter;

        public void Dispose() => SongCore.Loader.SongsLoadedEvent -= LoadWaiter;

#if NEW_VERSION
        private static void LoadWaiter(SongCore.Loader loader, ConcurrentDictionary<string, BeatmapLevel> maps)
#else
        private static void LoadWaiter(SongCore.Loader loader, ConcurrentDictionary<string, CustomPreviewBeatmapLevel> maps)
#endif
        {
            lock (LoadWaiterLock)
                Monitor.PulseAll(LoadWaiterLock);
        }

        private bool CheckForCustomPlaylist(string name)
        {
            string path = _config.CustomPlaylistPath.Length > 0 ? Path.Combine(ResourcePaths.CUSTOM_PLAYLISTS, _config.CustomPlaylistPath) : ResourcePaths.CUSTOM_PLAYLISTS;

            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                return false;
            }

            return Directory.GetFiles(path).Any(file => file.Contains(name));
        }

        internal IEnumerable<PlaylistUtils.PlaylistMapInfo> GetMapsUnplayed(APCategory type)
        {
            HashSet<Guid> playerScoreDiffIds = [.. (type == APCategory.Overall ? _serialHandler.PlayerScores : _serialHandler.CategoryPlayerScores[(int)type])
                .Select(score => score.DifficultyId)];

            bool Filter(AccSaberBasicDifficulty diff)
            {
                APCategory? category = diff.Category;
                return category is not null && category.Value == type;
            }

            IEnumerable<AccSaberBasicDifficulty> diffs = type == APCategory.Overall ? _serialHandler.CachedDifficulties :
                _serialHandler.CachedDifficulties.Where(Filter);

            return GetMapsUnplayed_Internal(type, diffs.Where(diff => playerScoreDiffIds.Contains(diff.DifficultyId)));
        }

        private IEnumerable<PlaylistUtils.PlaylistMapInfo> GetMapsUnplayed_Internal(APCategory type, IEnumerable<AccSaberBasicDifficulty> playerDiffs)
        {
            HashSet<AccSaberBasicDifficulty> playerDiffSet = [.. playerDiffs];
            IEnumerable<AccSaberBasicDifficulty> diffs;

            if (type == APCategory.Overall)
                diffs = _serialHandler.CachedDifficulties.Where(diff => !playerDiffSet.Contains(diff));
            else
                diffs = _serialHandler.CachedDifficulties.Where(diff => diff.Category is not null && diff.Category.Value == type && !playerDiffSet.Contains(diff));

            return _playlistUtils.GetPlaylistData(diffs.Select(diff => diff.DifficultyId));
        }

        internal async Task<IEnumerable<PlaylistUtils.PlaylistMapInfo>?> GetMapsAp(APCategory type, string playerId, float apThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            IEnumerable<AccSaberBasicDifficulty>? scores = (await _accApi.GetMapsAboveThreshold(playerId, apThreshold, type))?.Cast<AccSaberBasicDifficulty>();

            if (scores is null)
                return null;

            int scoreSize = scores.Count();

            StatusTextChanged?.Invoke($"Found {scoreSize} {(scoreSize == 1 ? "map" : "maps")}.");

            IEnumerable<Guid> ids = scores.Select(entry => entry.DifficultyId);

            if ((comp & ComparisonType.LT) != 0)
            {
                HashSet<Guid> idSet = [.. ids];
                ids = _serialHandler.CachedDifficulties.Where(diff => diff.Category == type && !idSet.Contains(diff.DifficultyId)).Select(diff => diff.DifficultyId);
            }

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        internal IEnumerable<PlaylistUtils.PlaylistMapInfo> GetMapsAp(APCategory type, float apThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            List<AccSaberPlayerScore> scores = [.. _serialHandler.PlayerScores.Where(score => score.Category == type && comp.Compare<float>(score.AP, apThreshold))];
            MyFloatComparer floatComp = new(comp.Invert());
            scores.Sort((a, b) => floatComp.Compare(a.AP, b.AP));

            IEnumerable<Guid> ids = scores.Select(entry => entry.DifficultyId);

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        internal async Task<IEnumerable<PlaylistUtils.PlaylistMapInfo>?> GetMapsAcc(APCategory type, string playerId, float accThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            string sort = (comp & ComparisonType.LT) != 0 ? "&sort=accuracy,desc" : "&sort=accuracy,asc";
            AccSaberPagedContent<AccSaberLeaderboardEntry>? scores = await _api.CallAPI_Json<AccSaberPagedContent<AccSaberLeaderboardEntry>>(string.Format(HelpfulPaths.APAPI_CATEGORY_SCORES, playerId, _categoryUtils.CategoryToReloadedCategoryId(type), 0, 50) + sort, _throttler);

            _serialHandler.PlayerScores.Where(score => comp.Compare<float>(score.Accuracy, accThreshold)).Select(entry => entry.DifficultyId);

            if (scores is null || scores.Content is null)
                return null;

            int scoreSize = scores.Content.Count;

            StatusTextChanged?.Invoke($"Found {scoreSize} {(scoreSize == 1 ? "map" : "maps")}.");

            SpecifiedComparer<float> comparer = comp.ToComparison<float>();

            IEnumerable<Guid> ids = scores.Content.Where(entry => comparer(entry.Accuracy, accThreshold)).Select(entry => entry.DifficultyId);

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        internal IEnumerable<PlaylistUtils.PlaylistMapInfo> GetMapsAcc(APCategory type, float accThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            List<AccSaberPlayerScore> scores = [.. _serialHandler.PlayerScores.Where(score => score.Category == type && comp.Compare<float>(score.Accuracy, accThreshold))];
            MyFloatComparer floatComp = new(comp.Invert());
            scores.Sort((a, b) => floatComp.Compare(a.Accuracy, b.Accuracy));

            IEnumerable<Guid> ids = scores.Select(entry => entry.DifficultyId);

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        internal async Task<IEnumerable<PlaylistUtils.PlaylistMapInfo>?> GetMapsScoreDate(APCategory type, string playerId, DateTime timeThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            string sort = (comp & ComparisonType.LT) != 0 ? "&sort=timeSet,desc" : "&sort=timeset,asc";

            string call = type is APCategory.Overall ?
                string.Format(HelpfulPaths.APAPI_SCORES, playerId, 0, 50) + sort :
                string.Format(HelpfulPaths.APAPI_CATEGORY_SCORES, playerId, _categoryUtils.CategoryToReloadedCategoryId(type), 0, 50) + sort;

            AccSaberPagedContent<AccSaberLeaderboardEntry>? scores = await _api.CallAPI_Json<AccSaberPagedContent<AccSaberLeaderboardEntry>>(call, _throttler);

            _serialHandler.PlayerScores.Where(score => comp.Compare<DateTime>(score.TimeSet, timeThreshold)).Select(entry => entry.DifficultyId);

            if (scores is null || scores.Content is null)
                return null;

            int scoreSize = scores.Content.Count;

            StatusTextChanged?.Invoke($"Found {scoreSize} {(scoreSize == 1 ? "map" : "maps")}.");

            SpecifiedComparer<DateTime> comparer = comp.ToComparison<DateTime>();

            IEnumerable<Guid> ids = scores.Content.Where(entry => comparer(entry.TimeSet, timeThreshold)).Select(entry => entry.DifficultyId);

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        internal IEnumerable<PlaylistUtils.PlaylistMapInfo> GetMapsScoreDate(APCategory type, DateTime timeThreshold, ComparisonType comp)
        {
            if (comp == ComparisonType.NONE)
                throw new ArgumentException("Comparison type cannot be none.");

            Func<AccSaberPlayerScore, bool> scorePredicate = type is APCategory.Overall ?
                score => comp.Compare<DateTime>(score.TimeSet, timeThreshold) :
                score => score.Category == type && comp.Compare<DateTime>(score.TimeSet, timeThreshold);

            List<AccSaberPlayerScore> scores = [.. _serialHandler.PlayerScores.Where(scorePredicate)];
            MyDatetimeComparer datetimeComp = new(comp.Invert());
            scores.Sort((a, b) => datetimeComp.Compare(a.TimeSet, b.TimeSet));

            IEnumerable<Guid> ids = scores.Select(entry => entry.DifficultyId);

            List<PlaylistUtils.PlaylistMapInfo> outp = _playlistUtils.GetPlaylistData(ids);

            if ((comp & ComparisonType.LT) != 0)
                outp.AddRange(GetMapsUnplayed(type));

            return outp;
        }

        /// <summary>
        /// Loads a playlist and optionally navigates to it.
        /// </summary>
        /// <param name="filename">The path or identifier of the playlist.</param>
        /// <param name="playlistName">The display name of the playlist.</param>
        /// <param name="maps">The map entries to include in the playlist.</param>
        /// <param name="customSyncData">Optional custom synchronization data for the playlist.</param>
        /// <param name="closeMenu">An optional action that closes the current menu before navigation.</param>
        /// <param name="statEvent">An optional callback for status text updates.</param>
        /// <param name="endEvent">Whether to raise the end event for custom playlists.</param>
        /// <returns>A task that represents the asynchronous playlist-loading operation.</returns>
        public async Task LoadPlaylist(string filename, string playlistName, IEnumerable<PlaylistUtils.PlaylistMapInfo> maps, string? customSyncData, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            StatusTextChanged += statEvent;

            if (!CheckForCustomPlaylist(filename))
                _playlistUtils.LoadPlaylist(filename, playlistName, maps, customSyncData, StatusTextChanged, endEvent);
            else if (endEvent)
                StatusTextChanged?.Invoke(null);

            if (closeMenu is not null)
                await GoToPlaylist(filename, closeMenu);

            StatusTextChanged -= statEvent;
        }

        /// <summary>
        /// Loads a playlist containing maps that meet the specified accuracy points threshold and comparison criteria.
        /// </summary>
        /// <param name="type">The accuracy points category used to filter the maps.</param>
        /// <param name="playerId">The identifier of the player whose map scores are used.</param>
        /// <param name="apThreshold">The accuracy points threshold used to filter the maps.</param>
        /// <param name="comp">The comparison operation applied to the accuracy points threshold.</param>
        /// <param name="closeMenu">An optional action that closes the menu after the playlist is loaded.</param>
        /// <param name="statEvent">An optional handler for status updates.</param>
        /// <param name="endEvent">Whether to clear the status text after the playlist load completes.</param>
        /// <returns>A task that represents the asynchronous playlist loading operation.</returns>
        public async Task LoadPlaylistAp(APCategory type, string playerId, float apThreshold, ComparisonType comp, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                if (comp == ComparisonType.NONE)
                    throw new ArgumentException("Comparison type cannot be none.");

                StatusTextChanged += statEvent;

                StatusTextChanged?.Invoke("Loading...");

                await _playerInfo.LoadTask;
                bool isMainPlayer = playerId.Equals(_playerInfo.PlayerID);

                string categoryName = _categoryUtils.CategoryToCategoryId(type).Code.Replace('_', '-');
                string thresholdDirection = (comp & ComparisonType.GT) != 0 ? "above" : "below";

                string filename = $"accsaber-reloaded-{categoryName}-{thresholdDirection}-{apThreshold:0.##}ap";
                string playlistName = $"{categoryName.Replace('-', ' ').CapitializeWords()} {thresholdDirection.Capitialize()} {apThreshold:0.##}ap";

                if (CheckForCustomPlaylist(filename))
                {
                    if (closeMenu is not null)
                        await GoToPlaylist(filename, closeMenu);
                    return;
                }

                IEnumerable<PlaylistUtils.PlaylistMapInfo>? maps = isMainPlayer ? GetMapsAp(type, apThreshold, comp) : await GetMapsAp(type, playerId, apThreshold, comp);

                if (maps is null)
                    return;

                await LoadPlaylist(filename, playlistName, maps, $"{comp.ToComparisonString()},{apThreshold},{playerId},{type},ap", closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an exception loading the threshold playlist.\n" + e);
            }
            finally
            {
                if (endEvent)
                    StatusTextChanged?.Invoke(null);

                StatusTextChanged -= statEvent;
            }
        }

        /// <summary>
        /// Loads a playlist containing maps that meet the specified accuracy threshold and comparison criteria.
        /// </summary>
        /// <param name="type">The accuracy category used to filter the maps.</param>
        /// <param name="playerId">The identifier of the player whose map scores are used.</param>
        /// <param name="accThreshold">The accuracy threshold used to filter the maps.</param>
        /// <param name="comp">The comparison operation applied to the accuracy threshold.</param>
        /// <param name="closeMenu">An optional action that closes the menu after the playlist is loaded.</param>
        /// <param name="statEvent">An optional handler for status updates.</param>
        /// <param name="endEvent">Whether to clear the status text after the playlist load completes.</param>
        /// <returns>A task that represents the asynchronous playlist loading operation.</returns>
        public async Task LoadPlaylistAcc(APCategory type, string playerId, float accThreshold, ComparisonType comp, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                if (comp == ComparisonType.NONE)
                    throw new ArgumentException("Comparison type cannot be none.");

                StatusTextChanged += statEvent;

                StatusTextChanged?.Invoke("Loading...");

                await _playerInfo.LoadTask;
                bool isMainPlayer = playerId.Equals(_playerInfo.PlayerID);

                string categoryName = _categoryUtils.CategoryToCategoryId(type).Code.Replace('_', '-');
                string thresholdDirection = (comp & ComparisonType.GT) != 0 ? "above" : "below";

                string filename = $"accsaber-reloaded-{categoryName}-{thresholdDirection}-{accThreshold * 100f:0.##}%";
                string playlistName = $"{categoryName.Replace('-', ' ').CapitializeWords()} {thresholdDirection.Capitialize()} {accThreshold * 100f:0.##}%";

                if (CheckForCustomPlaylist(filename))
                {
                    if (closeMenu is not null)
                        await GoToPlaylist(filename, closeMenu);
                    return;
                }

                IEnumerable<PlaylistUtils.PlaylistMapInfo>? maps = isMainPlayer ? GetMapsAcc(type, accThreshold, comp) : await GetMapsAcc(type, playerId, accThreshold, comp);

                if (maps is null)
                    return;

                await LoadPlaylist(filename, playlistName, maps, $"{comp.ToComparisonString()},{accThreshold},{playerId},{type},accuracy", closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an exception loading the threshold playlist.\n" + e);
            }
            finally
            {
                if (endEvent)
                    StatusTextChanged?.Invoke(null);

                StatusTextChanged -= statEvent;
            }
        }

        /// <summary>
        /// Loads a playlist based off of <paramref name="playerId"/>'s scores. Specifically, when those scores were
        /// set.
        /// </summary>
        /// <param name="type">The category of the playlist to load.</param>
        /// <param name="playerId">The ID of the player whose scores to use.</param>
        /// <param name="timeThreshold">The timestamp to use as a threshold.</param>
        /// <param name="comp">The comparison type to use.</param>
        /// <param name="closeMenu">The menu to close after loading the playlist.</param>
        /// <param name="statEvent">The event to trigger when the status changes.</param>
        /// <param name="endEvent">Whether to trigger the status change event when done.</param>
        /// <returns>The task that represents the asynchronous operation.</returns>
        public async Task LoadPlaylist(APCategory type, string playerId, DateTime timeThreshold, ComparisonType comp, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                if (comp == ComparisonType.NONE)
                    throw new ArgumentException("Comparison type cannot be none.");

                StatusTextChanged += statEvent;

                StatusTextChanged?.Invoke("Loading...");

                await _playerInfo.LoadTask;
                bool isMainPlayer = playerId.Equals(_playerInfo.PlayerID);

                string categoryName = _categoryUtils.CategoryToCategoryId(type).Code.Replace('_', '-');
                string thresholdDirection = (comp & ComparisonType.GT) != 0 ? "after" : "before";
                string dateStr = timeThreshold.ToString("dd/MM/yyyy").Replace('/', '-');

                string filename = $"accsaber-reloaded-{categoryName}-{thresholdDirection}-{dateStr}";
                string playlistName = $"{categoryName.Replace('-', ' ').CapitializeWords()} {thresholdDirection.Capitialize()} {timeThreshold:d}";

                if (CheckForCustomPlaylist(filename))
                {
                    if (closeMenu is not null)
                        await GoToPlaylist(filename, closeMenu);
                    return;
                }

                IEnumerable<PlaylistUtils.PlaylistMapInfo>? maps = isMainPlayer ? GetMapsScoreDate(type, timeThreshold, comp) : await GetMapsScoreDate(type, playerId, timeThreshold, comp);

                if (maps is null)
                    return;

                await LoadPlaylist(filename, playlistName, maps, $"{comp.ToComparisonString()},{dateStr},{playerId},{type},scoreDate", closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an exception loading the threshold playlist.\n" + e);
            }
            finally
            {
                if (endEvent)
                    StatusTextChanged?.Invoke(null);

                StatusTextChanged -= statEvent;
            }
        }

        public async Task LoadPlaylist(APCategory type, ThresholdList<DateTime> thresholds, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            if (thresholds.Thresholds.Count == 0)
                return;

            Threshold<DateTime> highest = thresholds.Aggregate(
                new Threshold<DateTime>(DateTime.MinValue, ComparisonType.GT),
                (max, threshold) => threshold.Value > max.Value ? threshold : max);

            bool multiple = thresholds.Thresholds.Count > 1;
            string transition, valString, nameString;

            if (multiple)
            {
                transition = "between";
                DateTime min = thresholds.Thresholds.Min(t => t.Value);
                valString = $"{min:dd-MM-yyyy}-and-{highest.Value:dd-MM-yyyy}";
                nameString = $"{min:d} and {highest.Value:d}";
            }
            else
            {
                transition = highest.CompType is ComparisonType.EQ ? "at" : (highest.CompType & ComparisonType.GT) > 0 ? "after" : "before";
                valString = $"{highest.Value:dd-MM-yyyy}";
                nameString = $"{highest.Value:d}";
            }

            string categoryName = _categoryUtils.CategoryToCategoryId(type).Code.Replace('_', '-');
            string filename = $"accsaber-reloaded-{categoryName}-{transition}-{valString}";
            string playlistName = $"{categoryName.Replace('-', ' ').CapitializeWords()} {transition.Capitialize()} {nameString:d}";

            if (CheckForCustomPlaylist(filename))
            {
                if (closeMenu is not null)
                    await GoToPlaylist(filename, closeMenu);
                return;
            }

            IEnumerable<Guid> mapIds = _serialHandler.CachedDifficulties.Where(d => thresholds.Filter(d.RankedAt)).Select(diff => diff.DifficultyId);

            string thresholdStr = string.Join("$", thresholds.Select(t => $"{t.CompType.ToComparisonString()}#{t.Value:ddMMyyyy}"));

            await LoadPlaylist(filename, playlistName, _playlistUtils.GetPlaylistData(mapIds), $"[d{thresholdStr}],,,{type},rankDate", closeMenu, statEvent);
        }

        /// <summary>
        /// Gets a playlist for <paramref name="playerId"/> of all the maps they are missing in category
        /// <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The category for which to load missing maps.</param>
        /// <param name="playerId">The ID of the player for whom to load missing maps.</param>
        /// <param name="closeMenu">The action to call when closing the menu.</param>
        /// <param name="statEvent">The event to call when updating the status text.</param>
        /// <param name="endEvent">Whether to invoke the status text event when done.</param>
        /// <returns>A task that represents the asynchronous playlist loading operation.</returns>
        public async Task LoadPlaylist(APCategory type, string playerId, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                StatusTextChanged += statEvent;

                string categoryName = _categoryUtils.CategoryToCategoryId(type).Code;

                string filename = $"accsaber-reloaded-missing-{playerId}-{categoryName.Replace('_', '-')}.bplist";

                if (!CheckForCustomPlaylist(filename))
                {

                    StatusTextChanged?.Invoke("Downloading...");

                    (byte[]? data, System.Net.Http.Headers.HttpContentHeaders? headers) = await _api.CallAPI_Bytes(string.Format(HelpfulPaths.APAPI_PLAYLIST_MISSING, playerId, categoryName), _throttler);

                    if (data is null)
                        throw new InvalidOperationException("Failed to download playlist data.");

                    filename = FilenameRegex.Match(headers!.GetValues("Content-Disposition").First()).Value;

                    StatusTextChanged?.Invoke("Saving...");

                    File.WriteAllBytes(Path.Combine(ResourcePaths.CUSTOM_PLAYLISTS, filename), data);

                    _playlistUtils.RefreshPlaylist(filename);
                }

                if (closeMenu is not null)
                    await GoToPlaylist(filename[..filename.LastIndexOf('.')], closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error($"There was an error loading the missing playlist for player id {playerId}!\n{e}");
            }
            finally
            {
                if (closeMenu is null)
                {
                    if (endEvent)
                        StatusTextChanged?.Invoke(null);

                    StatusTextChanged -= statEvent;
                }
            }
        }

        /// <summary>
        /// Loads the playlist for the specified category, downloading it if needed.
        /// </summary>
        /// <remarks>If a matching custom playlist is unavailable, the playlist is downloaded, saved, and
        /// refreshed.</remarks>
        /// <param name="type">The category of playlist to load.</param>
        /// <param name="closeMenu">The action used when navigating to the loaded playlist; if null, navigation is skipped.</param>
        /// <param name="statEvent">The callback subscribed to playlist status updates.</param>
        /// <param name="endEvent">Whether to raise a final status update clearing the status when <paramref name="closeMenu"/> is null.</param>
        /// <returns>A task that represents the asynchronous playlist loading operation.</returns>
        public async Task LoadPlaylist(APCategory type, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                StatusTextChanged += statEvent;

                string categoryName = _categoryUtils.CategoryToCategoryId(type).Code;

                string filename = $"accsaber-reloaded-{categoryName.Replace('_', '-')}.bplist";

                // Plugin.Log.Info($"{Directory.GetFiles(ResourcePaths.CUSTOM_PLAYLISTS).Print()}");

                if (!CheckForCustomPlaylist(filename))
                {

                    StatusTextChanged?.Invoke("Downloading...");

                    (byte[]? data, System.Net.Http.Headers.HttpContentHeaders? headers) = await _api.CallAPI_Bytes(string.Format(HelpfulPaths.APAPI_PLAYLIST, categoryName), _throttler);

                    if (data is null)
                        throw new InvalidOperationException("Failed to download playlist data.");

                    filename = FilenameRegex.Match(headers!.GetValues("Content-Disposition").First()).Value;

                    StatusTextChanged?.Invoke("Saving...");

                    File.WriteAllBytes(Path.Combine(ResourcePaths.CUSTOM_PLAYLISTS, filename), data);

                    _playlistUtils.RefreshPlaylist(filename);
                }

                if (closeMenu is not null)
                    await GoToPlaylist(filename[..filename.LastIndexOf('.')], closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error($"There was an issue loading the playlist of type {type}\n{e}");
            }
            finally
            {
                if (closeMenu is null)
                {
                    if (endEvent)
                        StatusTextChanged?.Invoke(null);

                    StatusTextChanged -= statEvent;
                }
            }
        }

        /// <summary>
        /// Loads a sniper playlist for the specified players and category.
        /// </summary>
        /// <remarks>Downloads and saves the playlist when it is not already available locally.</remarks>
        /// <param name="sniperId">The identifier of the sniper.</param>
        /// <param name="targetId">The identifier of the target.</param>
        /// <param name="category">The category used to select the playlist.</param>
        /// <param name="closeMenu">An action that closes the menu after the playlist is loaded.</param>
        /// <param name="statEvent">An optional status callback.</param>
        /// <param name="endEvent">Whether to raise a final status event.</param>
        /// <returns>A task that represents the asynchronous load operation.</returns>
        public async Task LoadPlaylist(string sniperId, string targetId, APCategory category, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            try
            {
                StatusTextChanged += statEvent;

                string filename = $"accsaber-snipe-{sniperId}-{targetId}-{_categoryUtils.CategoryToCategoryId(category).Code.Replace('_', '-')}.bplist";

                if (!CheckForCustomPlaylist(filename))
                {
                    StatusTextChanged?.Invoke("Downloading...");

                    (byte[]? data, System.Net.Http.Headers.HttpContentHeaders? headers) = await _api.CallAPI_Bytes(string.Format(HelpfulPaths.APAPI_PLAYLIST_SNIPE, sniperId, targetId, 0, _categoryUtils.CategoryToCategoryId(category).Code), _throttler);

                    if (data is null)
                        throw new InvalidOperationException("Failed to download playlist data.");

                    filename = FilenameRegex.Match(headers!.GetValues("Content-Disposition").First()).Value;

                    StatusTextChanged?.Invoke("Saving...");

                    File.WriteAllBytes(Path.Combine(ResourcePaths.CUSTOM_PLAYLISTS, filename), data);

                    _playlistUtils.RefreshPlaylist(filename);
                }

                if (closeMenu is not null)
                    await GoToPlaylist(filename[..filename.LastIndexOf('.')], closeMenu);
            }
            catch (Exception e)
            {
                Plugin.Log.Error($"There was an issue loading the sniper playlist for sniper {sniperId} and target {targetId} in category {category}\n{e}");
            }
            finally
            {
                if (closeMenu is null)
                {
                    if (endEvent)
                        StatusTextChanged?.Invoke(null);

                    StatusTextChanged -= statEvent;
                }
            }
        }

        /// <summary>
        /// Opens a playlist in the solo level selection flow.
        /// </summary>
        /// <remarks>Signals "Loading..." while the playlist is being resolved and removes the status
        /// callback after the operation completes.</remarks>
        /// <param name="filename">The filename of the playlist to open.</param>
        /// <param name="closeMenu">The action that closes the current menu.</param>
        /// <param name="statEvent">The optional status callback that receives loading and completion updates.</param>
        /// <param name="endEvent">Whether to clear the status text after the playlist is opened.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task GoToPlaylist(string filename, Action closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            StatusTextChanged += statEvent;

            StatusTextChanged?.Invoke("Loading...");

            IEnumerator PresentCoroutine()
            {
                yield return new WaitForEndOfFrame();

                try
                {
#if NEW_VERSION
                    BeatmapLevelPack? levelPack = null;
#else
                    IBeatmapLevelPack? levelPack = null;
#endif

                    levelPack = _playlistUtils.GetPlaylistLevelpack(filename);

                    // Plugin.Log.Info("levelPack null? " + (levelPack is null));
                    if (levelPack is null)
                        yield break;

                    closeMenu();

#if NEW_VERSION
                    LevelSelectionFlowCoordinator.State flow = new(SelectLevelCategoryViewController.LevelCategory.CustomSongs, levelPack, default, null);
#else
                    LevelSelectionFlowCoordinator.State flow = new(SelectLevelCategoryViewController.LevelCategory.CustomSongs, levelPack, new EmptyDifficultyBeatmap());
#endif

                    _soloCoordinator.Setup(flow);

                    _mainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf().PresentFlowCoordinator(_soloCoordinator, immediately: true);
                }
                catch (Exception e)
                {
                    Plugin.Log.Error("There was an error going to the map!\n" + e);
                }
                finally
                {
                    if (endEvent)
                        StatusTextChanged?.Invoke(null);

                    StatusTextChanged -= statEvent;
                }
            }

            _mainFlowCoordinator.StartCoroutine(PresentCoroutine());
        }

        /// <summary>
        /// Loads a cached map and difficulty, then presents the level in the solo level selection flow.
        /// </summary>
        /// <remarks>
        /// For more information, see
        /// <see href="https://github.com/kinsi55/BeatSaber_BetterSongSearch/blob/master/UI/SelectedSongView.cs#L186"/>
        /// </remarks>
        /// <param name="diffId">The identifier of the difficulty to open.</param>
        /// <param name="targetPlayerId">
        /// The player identifier whose leaderboard page is shown, or <see langword="null" /> to omit the action.
        /// </param>
        /// <param name="closeMenu">
        /// The action that closes the current menu before presenting the level, or <see langword="null" />.
        /// </param>
        /// <param name="statEvent">
        /// The handler that receives loading status updates, or <see langword="null" />.
        /// </param>
        /// <param name="endEvent">
        /// <see langword="true" /> to clear the loading status when loading finishes; otherwise,
        /// <see langword="false" />.
        /// </param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task GoToSong(Guid diffId, string? targetPlayerId, Action? closeMenu, Action<string?>? statEvent = null, bool endEvent = true)
        {
            AsyncLock.Releaser? locker = await OpenMapLock.TryLockAsync();

            if (locker is null)
                return;

            using (locker.Value)
            {
                StatusTextChanged += statEvent;

                StatusTextChanged?.Invoke("Loading...");

                AccSaberBasicMap map = null!;
                AccSaberBasicDifficulty? cachedDiff = null;
                string? hash = null;

                (AccSaberBasicMap map, AccSaberBasicDifficulty diff)? mapData = await _serialHandler.GetMapWithDifficulty(diffId);

                if (mapData is null)
                {
                    Plugin.Log.Critical("Somehow you have a mission for a level that isn't cached!! Please report this on Discord.");
                    if (endEvent)
                        StatusTextChanged?.Invoke(null);
                    StatusTextChanged -= statEvent;
                    return;
                }
                else
                {
                    map = mapData.Value.map;
                    cachedDiff = mapData.Value.diff;
                    hash = map.Hash;
                }
#if NEW_VERSION
                BeatmapLevel? level = SongCore.Loader.GetLevelByHash(hash.ToUpper()) ?? await DownloadSong(map);
#else
                IBeatmapLevel? level = (await SongCore.Loader.BeatmapLevelsModelSO.GetBeatmapLevelAsync(header + hash.ToUpper(), CancellationToken.None)).beatmapLevel ?? await DownloadSong(map);
#endif
                if (endEvent)
                    StatusTextChanged?.Invoke(null);

                if (level is null)
                {
                    Plugin.Log.Warn("Cannot open the map '" + header + hash.ToUpper() + "'.");
                    StatusTextChanged -= statEvent;
                    return;
                }

                void PresentOnMainThread()
                {
                    try
                    {

                        closeMenu?.Invoke();

#if NEW_VERSION
                        BeatmapKey key = level.GetBeatmapKeys().First(k => k.difficulty == cachedDiff.Difficulty && string.Equals(k.beatmapCharacteristic.serializedName, cachedDiff.Characteristic, StringComparison.OrdinalIgnoreCase));

                        LevelSelectionFlowCoordinator.State flow = new(SelectLevelCategoryViewController.LevelCategory.All, SongCore.Loader.CustomLevelsPack, in key, level);
#else
                        IDifficultyBeatmapSet diffSet = level.beatmapLevelData.difficultyBeatmapSets.First(set => set.beatmapCharacteristic.serializedName.Equals(cachedDiff.Characteristic, StringComparison.OrdinalIgnoreCase));
                        IDifficultyBeatmap diff = diffSet.difficultyBeatmaps.First(difficulty => difficulty.difficulty == cachedDiff.Difficulty);

                        LevelSelectionFlowCoordinator.State flow = new(SelectLevelCategoryViewController.LevelCategory.All, SongCore.Loader.CustomLevelsPack, diff);
#endif

                        _soloCoordinator.Setup(flow);

                        _mainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf().PresentFlowCoordinator(_soloCoordinator, immediately: true);

#if V41
                        StandardLevelDetailViewController? sldvc = UnityEngine.Object.FindFirstObjectByType<StandardLevelDetailViewController>();
#else
                        StandardLevelDetailViewController? sldvc = UnityEngine.Object.FindObjectOfType<StandardLevelDetailViewController>();
#endif
                        StandardLevelDetailView? sldv = sldvc?.GetField<StandardLevelDetailView, StandardLevelDetailViewController>("_standardLevelDetailView");

#if NEW_VERSION
                        if (sldv is not null && sldv.beatmapKey != key)
                        {
                            sldv.SetContent(
                                level,
                                BeatmapDifficultyMask.All,
                                [],
                                key.difficulty,
                                key.beatmapCharacteristic,
                                sldv.GetField<PlayerData, StandardLevelDetailView>("_playerData"));
                            typeof(StandardLevelDetailView).GetMethod("TriggerEvent", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance).Invoke(sldv, []);
                        }
#else
                        if (sldv is not null && sldv.selectedDifficultyBeatmap.difficulty != diff.difficulty)
                        {
                            sldv.SetContent(level, diff.difficulty, diff.parentDifficultyBeatmapSet.beatmapCharacteristic, sldv.GetField<PlayerData, StandardLevelDetailView>("_playerData"));
                            sldv.GetField<Action<StandardLevelDetailView, IDifficultyBeatmap>, StandardLevelDetailView>("didChangeDifficultyBeatmapEvent").Invoke(sldv, diff);
                        }
#endif
                        if (targetPlayerId is not null)
                            _leaderboardVC.ShowPlayerPage(targetPlayerId);
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.Error("There was an error going to the map!\n" + e);
                    }
                    finally
                    {
                        StatusTextChanged -= statEvent;
                    }
                }

                _threadDispatcher.EnqueueAction(PresentOnMainThread);

            }
        }

#if NEW_VERSION
        public async Task<BeatmapLevel?> DownloadSong(AccSaberBasicMap cachedMap)
#else
        public async Task<IBeatmapLevel?> DownloadSong(AccSaberBasicMap cachedMap)
#endif
        {
            try
            {
                StatusTextChanged?.Invoke("Downloading...");

                (byte[]? map, System.Net.Http.Headers.HttpContentHeaders? headers) = await _api.CallAPI_Bytes(string.Format(HelpfulPaths.BEATSAVER_DOWNLOAD, cachedMap.Hash.ToLowerInvariant()), null);

                if (map is null)
                    return null;

                using Stream stream = new MemoryStream(map);
                using ZipArchive zip = new(stream, ZipArchiveMode.Read);

                string folderName = FilenameStarRegex.Match(headers!.GetValues("Content-Disposition").First()).Groups["name"].Value[..^4];
                folderName = Uri.UnescapeDataString(folderName);

                string folderPath = Path.Combine(ResourcePaths.CUSTOM_SONGS, folderName);

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                zip.ExtractToDirectory(folderPath);

                SongCore.Loader.Instance.RefreshSongs(false);

                await Task.Run(() =>
                {
                    lock (LoadWaiterLock)
                        Monitor.Wait(LoadWaiterLock, 15_000);
                });

#if NEW_VERSION
                return SongCore.Loader.BeatmapLevelsModelSO.GetBeatmapLevel(header + cachedMap.Hash.ToUpper());
#else
                // return SongCore.Loader.BeatmapLevelsModelSO.GetBeatmapLevelIfLoaded(header + cachedMap.Hash.ToUpper());
                return (await SongCore.Loader.BeatmapLevelsModelSO.GetBeatmapLevelAsync(header + cachedMap.Hash.ToUpper(), CancellationToken.None)).beatmapLevel;
#endif
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error downloading the map!\n" + e);
                return null;
            }
        }
    }
}
