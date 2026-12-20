using System;
using AccSaber.Models.Base;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Zenject;

namespace AccSaber.Utils.JsonConverters
{
    internal sealed class CategoryJsonConverter : JsonConverter
    {
        private readonly DiContainer _container;

        public CategoryJsonConverter(DiContainer container)
        {
            _container = container;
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

            object instance = existingValue ?? _container.Instantiate(objectType);

            JObject jObject = JObject.Load(reader);
            serializer.Populate(jObject.CreateReader(), instance);

            return instance;
        }

        public override bool CanConvert(Type objectType) => typeof(ICategoryModel).IsAssignableFrom(objectType);

    }
}
