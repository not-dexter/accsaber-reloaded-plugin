using System;
using AccSaber.Utils.Misc;
using Newtonsoft.Json;

namespace AccSaber.Utils.JsonConverters
{
    internal sealed class DateRangeJsonConverter : JsonConverter<DateRange>
    {
        public override DateRange? ReadJson(JsonReader reader, Type objectType, DateRange? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return null;

            if (hasExistingValue && existingValue is not null)
                return existingValue;

            string? raw = reader.Value as string;

            if (string.IsNullOrWhiteSpace(raw))
                return null;

            return new DateRange(raw!);
        }

        public override void WriteJson(JsonWriter writer, DateRange? value, JsonSerializer serializer)
        {
            if (value is not null)
                writer.WriteValue(value.ToString());
            else
                writer.WriteNull();
        }
    }
}
