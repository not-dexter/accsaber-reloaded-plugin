using System;
using System.Reflection;
using AccSaber.Models.Base;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AccSaber.Utils.JsonConverters
{
#if NEW_VERSION
    internal sealed class CategoryJsonConverter : JsonConverter<ICategoryHelperModel>
    {
        private readonly CategoryUtils _utils;

        public CategoryJsonConverter(CategoryUtils utils)
        {
            _utils = utils;
        }

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, ICategoryHelperModel? value, JsonSerializer serializer)
        {
            if (value is not null)
                JToken.FromObject(value).WriteTo(writer);
        }

        public override ICategoryHelperModel? ReadJson(JsonReader reader, Type objectType, ICategoryHelperModel? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            ICategoryHelperModel instance;

            if (!hasExistingValue)
            {
                ConstructorInfo? constructor = objectType.GetConstructor([]);

                if (constructor is null)
                    return null;

                if (constructor.Invoke([]) is ICategoryHelperModel model)
                    instance = model;
                else
                    return null;
            }
            else
            {
                instance = existingValue!;
            }

            instance.CategoryHelper = _utils;

            JObject jObject = JObject.Load(reader);
            serializer.Populate(jObject.CreateReader(), instance);

            return instance;
        }
    }
#else
    internal sealed class CategoryJsonConverter : JsonConverter
    {
        private readonly CategoryUtils _utils;

        public CategoryJsonConverter(CategoryUtils utils)
        {
            _utils = utils;
        }

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value is not null)
                JToken.FromObject(value).WriteTo(writer);
        }

        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null || existingValue is not null and not ICategoryHelperModel)
                return null;

            ICategoryHelperModel instance;

            if (existingValue is null)
            {
                ConstructorInfo? constructor = objectType.GetConstructor([]);

                if (constructor is null)
                    return null;

                if (constructor.Invoke([]) is ICategoryHelperModel model)
                    instance = model;
                else
                    return null;
            }
            else
            {
                instance = (ICategoryHelperModel)existingValue;
            }

            instance.CategoryHelper = _utils;

            JObject jObject = JObject.Load(reader);
            serializer.Populate(jObject.CreateReader(), instance);

            return instance;
        }

        public override bool CanConvert(Type objectType) => typeof(ICategoryHelperModel).IsAssignableFrom(objectType);
    }
#endif
}
