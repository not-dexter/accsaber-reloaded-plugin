using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using AccSaber.Consts;
using AccSaber.Models.Base;
using AccSaber.Models.CacheModels;
using AccSaber.Utils.Abstract;
using AccSaber.Utils.JsonConverters;
using AccSaber.Utils.Misc;
using Newtonsoft.Json;
using Zenject;

namespace AccSaber.Utils
{
    internal class SerializerUtils : AsyncInit, IInitializable, IDisposable
    {
        [Inject] private readonly SerializationHandler handler = null!;
        [Inject(Id = MiscConsts.ModId)] private readonly JsonSerializerSettings serializerSettings = null!;
        [Inject] private readonly CategoryUtils utils = null!;
        [Inject] private readonly DiContainer container = null!;

        private JsonSerializer serializer = null!;

        private readonly List<AccSaberSerializedCache> caches;

        public IReadOnlyList<AccSaberSerializedCache> Caches;

        public SerializerUtils()
        {
            caches = [];
            Caches = caches.AsReadOnly();
        }

        public override void Initialize()
        {
            SetupGlobalSerializer();
            base.Initialize();
        }

        public void Dispose()
        {
            try
            {
                Save();
            }
            catch (Exception e)
            {
                Plugin.Log.Error($"There was an error when saving the caches!\n{e}");
            }
        }

        private void SetupGlobalSerializer()
        {
            serializerSettings.Converters.Add(new CategoryJsonConverter(utils));
            serializerSettings.Converters.Add(new InjectionJsonConverter(container, type => typeof(IInjectableModel).IsAssignableFrom(type)));
            serializerSettings.Converters.Add(new DateRangeJsonConverter());

            serializerSettings.NullValueHandling = NullValueHandling.Ignore;

            serializer = JsonSerializer.Create(serializerSettings);
        }

        protected override async Task LoadInitTask()
        {
            try
            {
                if (!Directory.Exists(ResourcePaths.ACC_SABER_DATA_FOLDER))
                    Directory.CreateDirectory(ResourcePaths.ACC_SABER_DATA_FOLDER);

                foreach (string key in handler.CacheInfos.Keys)
                {
                    if (handler.CacheInfos.TryGetValue(key, out SerializationHandler.CacheInfo cacheInfo))
                    {
                        AccSaberSerializedCache? cache = Load(Path.Combine(ResourcePaths.ACC_SABER_DATA_FOLDER, key + ".json"), cacheInfo.CacheType);

                        if (cache is null || !await cacheInfo.Validate(cache))
                        {
                            if (cacheInfo.Load is not null)
                                cache = await cacheInfo.Load();
                            else
                            {
                                cache = (AccSaberSerializedCache)cacheInfo.CacheType.GetConstructor([]).Invoke([]);
                                cache.LastUpdated = DateTime.UtcNow;
                            }

                        }

                        cache.Name = key;

                        caches.Add(cache);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error($"There was an error loading the cache files.\n{e}");
            }
        }

        private AccSaberSerializedCache? Load(string file, Type serializedType)
        {
            try
            {
                if (File.Exists(file))
                {
                    using StreamReader sr = new(file);
                    using JsonReader reader = new JsonTextReader(sr);

                    return (AccSaberSerializedCache?)serializer.Deserialize(reader, serializedType);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e);
            }

            return null;
        }

        private void Save()
        {
            if (!Directory.Exists(ResourcePaths.ACC_SABER_DATA_FOLDER))
                Directory.CreateDirectory(ResourcePaths.ACC_SABER_DATA_FOLDER);

            foreach (AccSaberSerializedCache cache in caches)
            {
                string filepath = Path.Combine(ResourcePaths.ACC_SABER_DATA_FOLDER, cache.Name + ".json");
                Save(filepath, cache);
            }
        }

        private void Save(string path, object data)
        {
            using StreamWriter sw = new(path);
            using JsonWriter writer = new JsonTextWriter(sw);

            serializer.Serialize(writer, data);
        }
    }
}
