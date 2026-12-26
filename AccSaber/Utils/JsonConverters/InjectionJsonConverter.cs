using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Zenject;

namespace AccSaber.Utils.JsonConverters
{
    public class InjectionJsonConverter : JsonConverter
    {
        private static readonly object _zenjectLock = new();

        private readonly DiContainer _container;
        private readonly Func<Type, bool>? _allowedTypes;

        public InjectionJsonConverter(DiContainer container, Func<Type, bool>? allowedTypes = null)
        {
            _container = container;
            _allowedTypes = allowedTypes;
        }

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value is not null)
                JToken.FromObject(value).WriteTo(writer);
        }

        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            object instance;

            lock (_zenjectLock)
            {
                instance = existingValue ?? _container.Instantiate(objectType);

                if (existingValue is not null)
                    _container.Inject(existingValue);
            }

            JObject jObject = JObject.Load(reader);
            serializer.Populate(jObject.CreateReader(), instance);

            return instance;
        }

        public override bool CanConvert(Type objectType) => _allowedTypes?.Invoke(objectType) ?? true;
    }
}
