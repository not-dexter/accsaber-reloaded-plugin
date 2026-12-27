using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AccSaber.Configuration;
using AccSaber.Models;
using AccSaber.Models.CacheModels;
using AccSaber.Utils.Misc;
using HarmonyLib;
using IPA.Utilities;
using Zenject;

namespace AccSaber.Utils
{
    internal class PlaylistUtils : IInitializable, IDisposable
    {
        public const string PlaylistAuthor = "Accsaber Reloaded";
        public const string CustomDataKey = "customSync";

        [Inject] private readonly LevelPackDetailViewController lpdvc = null!;
        [Inject] private readonly LevelUtils levelUtils = null!;
        [Inject] private readonly SerializationHandler serialHandler = null!;
        [Inject] private readonly PlayerSocialLife playerInfo = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly PluginConfig pluginConfig = null!;

        [BeatSaberMarkupLanguage.Attributes.UIComponent("customSyncButton")] private readonly UnityEngine.UI.Button customSyncButton = null!;

        private Assembly? playlistManager = null, playlistLib = null;
        private static object? pdvbcInstance = null;

        private Delegate? handler;

        private object? currentManagerInstance;
        private object? currentPlaylist;
        private string? currentCustomData;

        public void Initialize()
        {
            bool playlistManagerExists = false;
            bool playlistLibExists = false;

            foreach (Assembly assemb in AppDomain.CurrentDomain.GetAssemblies())
            {
                string assembName = assemb.GetName().Name;

                if (!playlistManagerExists && assembName.Equals("PlaylistManager"))
                {
                    playlistManagerExists = true;
                    playlistManager = assemb;
                }
                else if (!playlistLibExists && assembName.Equals("BeatSaberPlaylistsLib"))
                {
                    playlistLibExists = true;
                    playlistLib = assemb;
                }
                else continue;

                if (playlistManagerExists && playlistLibExists)
                    break;
            }

            if (playlistManager is null)
                return;

            try
            {
                const string bsmlContent = "<icon-button id='customSyncButton' icon='PlaylistManager.Icons.Sync.png' anchor-pos-x='51' anchor-pos-y='-3' hover-hint='Sync Playlist' on-click='syncPlaylist' active='false'/>";
                VersionUtils.BSMLParser_Instance.Parse(bsmlContent, lpdvc.GetField<UnityEngine.GameObject, LevelPackDetailViewController>("_detailWrapper"), this);
                customSyncButton.transform.localScale *= 0.6f;
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an exception parsing the custom sync button!\n" + e);
            }

            try
            {
                Type pdvbc = playlistManager.GetType("PlaylistManager.UI.PlaylistDetailViewButtonsController");
                MethodInfo meth = AccessTools.Method(pdvbc, "Initialize");
                Plugin.harmony.Patch(meth, new(typeof(PlaylistUtils).GetMethod("SetPdvbc", BindingFlags.NonPublic | BindingFlags.Static)));
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error getting PlaylistManager class instances\n" + e);
            }

            try
            {
                if (handler is null)
                {
                    Type eventType = playlistManager.GetType("PlaylistManager.Utilities.Events");
                    EventInfo eventInfo = eventType.GetEvent("playlistSelected");
                    MethodInfo methodInfo = typeof(PlaylistUtils).GetMethod("OnPlaylistSelected", BindingFlags.NonPublic | BindingFlags.Instance);

                    handler = Delegate.CreateDelegate(eventInfo.EventHandlerType, this, methodInfo);
                    eventInfo.AddEventHandler(null, handler);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an issue with binding OnPlaylistSelected!\n" + e);
            }
        }

        public void Dispose()
        {
            try
            {
                if (handler is null || playlistManager is null)
                    return;

                playlistManager.GetType("PlaylistManager.Utilities.Events").GetEvent("playlistSelected").RemoveEventHandler(null, handler);
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
            }
        }

        private static void SetPdvbc(object __instance) => pdvbcInstance = __instance;

        private void OnPlaylistSelected(object playlist, object playlistManager)
        {
            // Plugin.Log.Info("This worked: " + playlist.ToString());
            currentPlaylist = playlist;
            currentManagerInstance = playlistManager;
            try
            {
                Type playlistType = playlistLib!.GetType("BeatSaberPlaylistsLib.Types.IPlaylist");
                object?[] customDataParams = [CustomDataKey, null];

                if ((bool)playlistType.GetMethod("TryGetCustomData").Invoke(playlist, customDataParams) && customDataParams[1] is string str)
                    currentCustomData = str;
                else
                    currentCustomData = null;

                customSyncButton.gameObject.SetActive(currentCustomData is not null);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error trying to handle the playlist event.\n" + e);
            }
        }

        [BeatSaberMarkupLanguage.Attributes.UIAction("syncPlaylist")]
        private async void SyncPlaylist()
        {
            if (currentCustomData is null)
                throw new Exception("This button shouldn't be able to be pressed if there is not custom data.");

            customSyncButton.interactable = false;

            try
            {
                string[] args = currentCustomData.Split(',');
                string comp = args[0];
                IComparable? threshold;
                ThresholdList<IComparable>? thresholds = null;

                if (!string.IsNullOrEmpty(args[1]))
                {
                    if (float.TryParse(args[1], out float floatThreshold))
                        threshold = floatThreshold;
                    else if (args[1].Count(c => c == '-') == 2 && args[1].Length == 10)
                    {
                        int day = int.Parse(args[1][0..2]);
                        int month = int.Parse(args[1][3..5]);
                        int year = int.Parse(args[1][6..]);

                        threshold = new DateTime(year, month, day);
                    }
                    else throw new Exception("Cannot parse threshold");
                }
                else
                {
                    threshold = null;
                }

                string playerId = args[2];
                APCategory category = (APCategory?)MiscUtils.ParseEnumGeneric<APCategory>(args[3]) ??
                    throw new ArgumentException($"The category \"{args[3]}\" cannot be parsed!");
                string type = args[4];

                ComparisonType? compType = null;

                if (comp[0] != '[')
                {
                    compType = comp.FromComparisonString();
                    if (compType == ComparisonType.NONE)
                    {
                        if (!Enum.TryParse(comp, out ComparisonType compTypeOut))
                        {
                            if (int.TryParse(comp, out int compNum) && compNum > 0)
                                compType = (ComparisonType)compNum;
                            else
                                throw new Exception($"The comparison type \"{comp}\" cannot be parsed!");
                        }
                        else
                            compType = compTypeOut;
                    }
                }
                else
                {
                    string[] compTypes = comp[2..^1].Split('$');
                    char typeIndicator = comp[1];

                    thresholds = [];

                    foreach (string s in compTypes)
                    {
                        string[] vals = s.Split('#');
                        IComparable paramVal;

                        switch (typeIndicator)
                        {
                            case 'd':
                                int day = int.Parse(vals[1][0..2]);
                                int month = int.Parse(vals[1][2..4]);
                                int year = int.Parse(vals[1][4..]);
                                paramVal = new DateTime(year, month, day);
                                break;
                            default:
                                throw new Exception("Cannot parse threshold");
                        }

                        thresholds.Add(new Threshold<IComparable>(paramVal, vals[0].FromComparisonString()));
                    }
                }

                bool requiresCompType = false;

                switch (type)
                {
                    case "ap":
                    case "accuracy":
                        if (threshold is null or not float)
                            throw new ArgumentException($"Invalid threshold type for '{type}' type.");
                        requiresCompType = true;
                        break;
                    case "scoreDate":
                        if (threshold is null or not DateTime)
                            throw new ArgumentException($"Invalid threshold type for '{type}' type.");
                        requiresCompType = true;
                        break;
                }

                if (requiresCompType)
                {
                    if (compType is null)
                        throw new ArgumentException($"Comparison type is required for the specified threshold type \"{type}\".");
                }
                else
                {
                    if (thresholds is null)
                        throw new ArgumentException($"Thresholds list is required for the specified threshold type \"{type}\".");
                }

                await playerInfo.LoadTask;
                bool isMainPlayer = playerId.Equals(playerInfo.PlayerID);

                IEnumerable<PlaylistMapInfo>? maps = null;
                switch (type)
                {
                    case "ap":
                        maps = isMainPlayer ? levelUtils.GetMapsAp(category, (float)threshold!, compType!.Value) : await levelUtils.GetMapsAp(category, playerId, (float)threshold!, compType!.Value);
                        break;
                    case "accuracy":
                        maps = isMainPlayer ? levelUtils.GetMapsAcc(category, (float)threshold!, compType!.Value) : await levelUtils.GetMapsAcc(category, playerId, (float)threshold!, compType!.Value);
                        break;
                    case "scoreDate":
                        maps = isMainPlayer ? levelUtils.GetMapsScoreDate(category, (DateTime)threshold!, compType!.Value) : await levelUtils.GetMapsScoreDate(category, playerId, (DateTime)threshold!, compType!.Value);
                        break;
                    case "rankDate":
                        maps = GetPlaylistData(serialHandler.CachedDifficulties.Where(d => thresholds!.Filter(d.RankedAt)).Select(diff => diff.DifficultyId));
                        break;
                }

                if (maps is null)
                    return;

                Type playlistLibManagerType = playlistLib!.GetType("BeatSaberPlaylistsLib.PlaylistManager");
                Type playlistType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.Playlist");
                Type playlistSongType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.PlaylistSong");

                playlistType.GetMethod("Clear").Invoke(currentPlaylist, null);

                MethodInfo addMap = playlistType.GetMethod("Add", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(string), typeof(string), typeof(string)], null);
                MethodInfo addDifficulty = playlistSongType.GetMethod("AddDifficulty", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(string)], null);

                foreach ((string? hash, IEnumerable<PlaylistDiffInfo>? diffInfo) in maps)
                {
                    object playlistSong = addMap.Invoke(currentPlaylist, [hash, null, null, null]);
                    foreach ((string? characteristic, BeatmapDifficulty diff) in diffInfo)
                        addDifficulty.Invoke(playlistSong, [characteristic, diff.ToString()]);
                }

                playlistType.GetMethod("RaisePlaylistChanged", BindingFlags.Public | BindingFlags.Instance).Invoke(currentPlaylist, null);
                playlistType.GetMethod("RaiseCoverImageChanged", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(currentPlaylist, null);
                playlistLibManagerType.GetMethod("StorePlaylist", BindingFlags.Public | BindingFlags.Instance, null, [playlistType, typeof(bool)], null).Invoke(currentManagerInstance, [currentPlaylist, true]);

                Type pluginConfig = playlistManager!.GetType("PlaylistManager.Configuration.PluginConfig");
                object pcInstance = pluginConfig.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);

                if (pdvbcInstance is null)
                    return;

                Type pdvbc = playlistManager.GetType("PlaylistManager.UI.PlaylistDetailViewButtonsController");
                int syncOption = (int)pluginConfig.GetProperty("SyncOption", BindingFlags.Public | BindingFlags.Instance).GetValue(pcInstance);

                if (syncOption == 1)
                    pdvbc.GetMethod("DownloadAccepted", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pdvbcInstance, null);
                else
                    pdvbc.GetMethod("DownloadRejected", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(pdvbcInstance, null);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error syncing the playlist.\n" + e);
            }
            finally
            {
                customSyncButton.interactable = true;
            }
        }

        public void DeleteCustomPlaylists()
        {
            if (playlistLib is null)
            {
                Plugin.Log.Warn("BeatSaberPlaylistsLib is not installed, cannot delete playlists.");
                return;
            }

            try
            {
                Type playlistLibManagerType = playlistLib.GetType("BeatSaberPlaylistsLib.PlaylistManager");
                Type playlistType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.IPlaylist");

                MethodInfo tryGetCustomData = playlistType.GetMethod("TryGetCustomData", BindingFlags.Public | BindingFlags.Instance);
                MethodInfo deletePlaylist = playlistLibManagerType.GetMethod("DeletePlaylist", BindingFlags.Public | BindingFlags.Instance, null, [playlistType], null);

                PropertyInfo playlistLibManagerProperty = playlistLibManagerType.GetProperty("DefaultManager", BindingFlags.Static | BindingFlags.Public);
                PropertyInfo playlistFilename = playlistType.GetProperty("Filename", BindingFlags.Public | BindingFlags.Instance);

                object managerInstance = playlistLibManagerProperty.GetValue(null);
                object playlistArray = playlistLibManagerType.GetMethod("GetAllPlaylists", BindingFlags.Instance | BindingFlags.Public, null, [typeof(bool)], null).Invoke(managerInstance, [true]);

                if (playlistArray is not IEnumerable<object> playlists)
                {
                    Plugin.Log.Error("There was an issue getting the playlists to delete!");
                    return;
                }

                object?[] customDataParams = [CustomDataKey, null];
                object? playlistManagerInstance = null;

                foreach (object playlist in playlists)
                {
                    if ((bool)tryGetCustomData.Invoke(playlist, customDataParams) && customDataParams[1] is string)
                    {
                        playlistManagerInstance ??= playlistLibManagerType.GetMethod("GetManagerForPlaylist", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [playlist]);

                        deletePlaylist.Invoke(playlistManagerInstance, [playlist]);
                    }
                }

                playlistLibManagerType.GetMethod("RefreshPlaylists", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [false]);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error deleting custom playlists!\n" + e);
            }
        }

        // Reflection adapted from: https://github.com/BeatLeader/beatleader-mod/blob/master/Source/7_Utils/Interop/Interops/PlaylistsLibInterop.cs#L10
        public void LoadPlaylist(string filename, string playlistName, IEnumerable<PlaylistMapInfo> maps, string? customSyncData, Action<string?>? statusUpdater = null, bool endEvent = true, bool overrideSettings = false)
        {
            try
            {
                if (playlistLib is null)
                {
                    Plugin.Log.Warn("BeatSaberPlaylistsLib is not installed, cannot create playlist.");
                    return;
                }

                if (!pluginConfig.AllowMultipleCustomPlaylists && !overrideSettings)
                {
                    statusUpdater?.Invoke("Deleting old playlists...");
                    DeleteCustomPlaylists();
                }

                if (pluginConfig.CustomPlaylistPath.Length > 0 && !overrideSettings)
                    filename = System.IO.Path.Combine(pluginConfig.CustomPlaylistPath, filename);

                statusUpdater?.Invoke("Creating...");

                Type playlistLibManagerType = playlistLib.GetType("BeatSaberPlaylistsLib.PlaylistManager");
                Type playlistType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.IPlaylist");
                Type playlistSongType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.PlaylistSong");

                PropertyInfo playlistLibManagerProperty = playlistLibManagerType.GetProperty("DefaultManager", BindingFlags.Static | BindingFlags.Public);

                object managerInstance = playlistLibManagerProperty.GetValue(null);

                object playlist = playlistLibManagerType.GetMethod("CreatePlaylist", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(string), typeof(string), typeof(string), typeof(string)], null)
                    .Invoke(managerInstance, [filename, playlistName, PlaylistAuthor, string.Empty, null]);

                statusUpdater?.Invoke("Adding...");

                MethodInfo addMap = playlistType.GetMethod("Add", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(string), typeof(string), typeof(string)], null);
                MethodInfo addDifficulty = playlistSongType.GetMethod("AddDifficulty", BindingFlags.Public | BindingFlags.Instance, null, [typeof(string), typeof(string)], null);

                foreach ((string? hash, IEnumerable<PlaylistDiffInfo>? diffInfo) in maps)
                {
                    object playlistSong = addMap.Invoke(playlist, [hash, null, null, null]);
                    foreach ((string? characteristic, BeatmapDifficulty diff) in diffInfo)
                        addDifficulty.Invoke(playlistSong, [characteristic, diff.ToString()]);
                }

                if (customSyncData is not null)
                    playlistType.GetMethod("SetCustomData", BindingFlags.Public | BindingFlags.Instance).Invoke(playlist, [CustomDataKey, customSyncData]);

                statusUpdater?.Invoke("Refreshing...");

                playlistLibManagerType.GetMethod("StorePlaylist", BindingFlags.Public | BindingFlags.Instance, null, [playlistType, typeof(bool)], null).Invoke(managerInstance, [playlist, true]);
                playlistLibManagerType.GetMethod("RefreshPlaylists", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [true]);

            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error making a playlist.\n" + e);
            }
            finally
            {
                if (endEvent)
                    statusUpdater?.Invoke(null);
            }
        }

        public void RefreshPlaylist(string filename, bool overrideSettings = false)
        {
            if (playlistLib is null)
            {
                Plugin.Log.Warn("BeatSaberPlaylistsLib is not installed, cannot refresh playlist.");
                return;
            }

            try
            {
                if (pluginConfig.CustomPlaylistPath.Length > 0 && !overrideSettings)
                    filename = System.IO.Path.Combine(pluginConfig.CustomPlaylistPath, filename);

                Type playlistLibManagerType = playlistLib.GetType("BeatSaberPlaylistsLib.PlaylistManager");
                Type playlistType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.IPlaylist");

                PropertyInfo playlistLibManagerProperty = playlistLibManagerType.GetProperty("DefaultManager", BindingFlags.Static | BindingFlags.Public);

                object managerInstance = playlistLibManagerProperty.GetValue(null);
                object? playlist = playlistLibManagerType.GetMethod("GetPlaylist", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [filename, true, null]);

                if (playlist is null)
                {
                    Plugin.Log.Warn($"Playlist \"{filename}\" cannot be found.");
                    return;
                }

                playlistLibManagerType.GetMethod("MarkPlaylistChanged", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [playlist]);
                playlistLibManagerType.GetMethod("RefreshPlaylists", BindingFlags.Public | BindingFlags.Instance).Invoke(managerInstance, [false]);
            }
            catch (Exception e)
            {
                Plugin.Log.Error("Issue refreshing the playlists.\n" + e);
            }
        }

#if NEW_VERSION
        public BeatmapLevelPack? GetPlaylistLevelpack(string filename)
#else
        public IBeatmapLevelPack? GetPlaylistLevelpack(string filename)
#endif
        {
            if (playlistLib is null)
            {
                Plugin.Log.Warn("BeatSaberPlaylistsLib is not installed, cannot get playlist levelpack.");
                return null;
            }

            try
            {
                Type playlistLibManagerType = playlistLib.GetType("BeatSaberPlaylistsLib.PlaylistManager");
                Type playlistType = playlistLib.GetType("BeatSaberPlaylistsLib.Types.IPlaylist");

                PropertyInfo playlistLibManagerProperty = playlistLibManagerType.GetProperty("DefaultManager", BindingFlags.Static | BindingFlags.Public);

                object managerInstance = playlistLibManagerProperty.GetValue(null);

                object[] playlists = (object[])playlistLibManagerType.GetMethod("GetAllPlaylists", BindingFlags.Public | BindingFlags.Instance, null, [typeof(bool)], null).Invoke(managerInstance, [true]);
                PropertyInfo filenameProperty = playlistType.GetProperty("Filename", BindingFlags.Public | BindingFlags.Instance);

                object? playlistWrapper = playlists.FirstOrDefault(list => filename.Equals((string)filenameProperty.GetValue(list)));

                // Plugin.Log.Info("filename = " + filename);
                // Plugin.Log.Info("playlists = " + string.Join(", ", playlists.Select(list => (string)filenameProperty.GetValue(list))));

                if (playlistWrapper is null)
                    return null;

#if NEW_VERSION
                return (BeatmapLevelPack)playlistType.GetProperty("PlaylistLevelPack", BindingFlags.Public | BindingFlags.Instance).GetValue(playlistWrapper);
#else
                return (IBeatmapLevelPack)playlistWrapper;
#endif
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error in trying to get the playlist level pack\n" + e);
                return null;
            }
        }

        public List<PlaylistMapInfo> GetPlaylistData(IEnumerable<Guid> mapDiffIds)
        {
            Dictionary<Guid, int> idSet = [];

            int count = 0;
            foreach (Guid id in mapDiffIds)
                idSet[id] = count++;

            PlaylistMapInfo[] maps = new PlaylistMapInfo[idSet.Count];

            foreach (AccSaberBasicMap map in serialHandler.CachedMaps)
            {
                AccSaberBasicDifficulty? basicDiff = map.Difficulties.FirstOrDefault(diff => idSet.ContainsKey(diff.DifficultyId));

                if (basicDiff is null)
                    continue;

                string hash = basicDiff.Hash;
                List<PlaylistDiffInfo> diffInfo = [];
                int index = int.MaxValue;

                do
                {
                    index = Math.Min(idSet[basicDiff.DifficultyId], index);
                    diffInfo.Add(new(basicDiff.Characteristic, basicDiff.Difficulty));
                    idSet.Remove(basicDiff.DifficultyId);
                    basicDiff = map.Difficulties.FirstOrDefault(diff => idSet.ContainsKey(diff.DifficultyId));
                } while (basicDiff is not null);

                maps[index] = new(hash, diffInfo);

                if (idSet.Count == 0)
                    break;
            }

            return [.. maps.Where(info => info != default)];
        }

        public readonly record struct PlaylistMapInfo(string Hash, IEnumerable<PlaylistDiffInfo> DiffInfo);

        public readonly record struct PlaylistDiffInfo(string Characteristic, BeatmapDifficulty Difficulty);
    }
}
