using System;
using System.Linq;
using Newtonsoft.Json;

namespace AccSaber.Utils.JsonConverters
{
#if NEW_VERSION
    public sealed class EnumJsonConverter<T>(bool ignoreCase) : JsonConverter<T?> where T : struct, Enum
    {
        private readonly bool _ignoreCase = ignoreCase;

        public EnumJsonConverter() : this(false) { }

        public override T? ReadJson(JsonReader reader, Type objectType, T? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            T? fallbackValue = hasExistingValue ? existingValue : null;

            if (reader.TokenType == JsonToken.Null)
                return fallbackValue;

            if (reader.TokenType != JsonToken.String)
                return fallbackValue;

            string? value = reader.Value as string;

            if (string.IsNullOrWhiteSpace(value))
                return fallbackValue;

            StringComparison comparison = _ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            bool nameExists = Enum.GetNames(typeof(T)).Any(name => string.Equals(name, value, comparison));

            if (!nameExists)
                return fallbackValue;

            object? outp = Enum.TryParse(typeof(T), value, _ignoreCase, out object item) ? item : null;
            return (T?)outp;
        }

        public override void WriteJson(JsonWriter writer, T? value, JsonSerializer serializer)
        {
            if (value.HasValue)
                writer.WriteValue(value.Value.ToString());
            else
                writer.WriteNull();
        }
    }

#else
    public sealed class EnumJsonConverter<T>(bool ignoreCase) : JsonConverter
        where T : struct, Enum
    {
        private readonly bool _ignoreCase = ignoreCase;

        public EnumJsonConverter()
            : this(false)
        {
        }

        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            object? fallbackValue = existingValue;

            if (reader.TokenType == JsonToken.Null)
            {
                return fallbackValue;
            }

            if (reader.TokenType != JsonToken.String)
            {
                return fallbackValue;
            }

            string? value = reader.Value as string;

            if (string.IsNullOrWhiteSpace(value))
            {
                return fallbackValue;
            }

            StringComparison comparison = _ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            bool nameExists = Enum.GetNames(typeof(T)).Any(name => string.Equals(name, value, comparison));

            if (!nameExists)
            {
                return fallbackValue;
            }

            object? outp = Enum.TryParse(value, _ignoreCase, out T item) ? item : null;
            return (T?)outp;
        }

        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            if (value is not null)
            {
                writer.WriteValue(value.ToString());
            }
            else
            {
                writer.WriteNull();
            }
        }

        public override bool CanConvert(Type objectType) =>
            // return typeof(T).IsAssignableFrom(objectType) || typeof(string).IsAssignableFrom(objectType);
            true;
    }
#endif
}
