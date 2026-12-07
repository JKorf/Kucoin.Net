using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Kucoin.Net.Converters
{
    internal sealed class SmallBalanceTargetAssetsConverter : JsonConverter<string[]>
    {
        public override string[]? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
                return [reader.GetString()!];

            return JsonSerializer.Deserialize(ref reader, (JsonTypeInfo<string[]>)options.GetTypeInfo(typeof(string[])));
        }

        public override void Write(Utf8JsonWriter writer, string[] value, JsonSerializerOptions options)
            => JsonSerializer.Serialize(writer, value, (JsonTypeInfo<string[]>)options.GetTypeInfo(typeof(string[])));
    }
}
