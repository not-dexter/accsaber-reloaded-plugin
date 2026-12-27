using System;
using System.Reflection;
using AccSaber.Models.Base;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AccSaber.Utils.JsonConverters
{
#if NEW_VERSION
    internal sealed class CategoryJsonConverter : JsonConverter<ICategoryModel>
    {
        private readonly CategoryUtils _utils;

        public CategoryJsonConverter(CategoryUtils utils)
        {
            _utils = utils;
        }

        public override bool CanWrite => false;

        public override void WriteJson(JsonWriter writer, ICategoryModel? value, JsonSerializer serializer)
        {
            if (value is not null)
                JToken.FromObject(value).WriteTo(writer);
        }

        public override ICategoryModel? ReadJson(JsonReader reader, Type objectType, ICategoryModel? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            ICategoryModel instance;

            if (!hasExistingValue)
            {
                ConstructorInfo? constructor = objectType.GetConstructor([]);

                if (constructor is null)
                    return null;

                if (constructor.Invoke([]) is ICategoryModel model)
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
            if (reader.TokenType == JsonToken.Null || existingValue is not null and not ICategoryModel)
                return null;

            ICategoryModel instance;

            if (existingValue is null)
            {
                ConstructorInfo? constructor = objectType.GetConstructor([]);

                if (constructor is null)
                    return null;

                if (constructor.Invoke([]) is ICategoryModel model)
                    instance = model;
                else
                    return null;
            }
            else
            {
                instance = (ICategoryModel)existingValue;
            }

            instance.CategoryHelper = _utils;

            JObject jObject = JObject.Load(reader);
            serializer.Populate(jObject.CreateReader(), instance);

            return instance;
        }

        public override bool CanConvert(Type objectType) => typeof(ICategoryModel).IsAssignableFrom(objectType);
    }
#endif
}
