using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.Tint;

namespace VaniFine.Utils;

public sealed class TintSourceConverter(IReadOnlyDictionary<string, Type> tints)
    : JsonConverter<TintSource>
{
    public override TintSource?
        ReadJson(JsonReader reader, Type objectType, TintSource? existingValue, bool hasExistingValue,
            JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null)
            return null;

        JObject obj = JObject.Load(reader);

        string? type = obj["type"]?.Value<string>();

        if (type is null)
            throw new JsonSerializationException("Tint source is missing 'type' property.");

        if (!tints.TryGetValue(type, out Type? targetType))
        {
            throw new JsonSerializationException($"Unknown tint source type '{type}'.");
        }

        var localSerializer = new JsonSerializer();

        foreach (var converter in serializer.Converters)
        {
            if (converter != this)
                localSerializer.Converters.Add(converter);
        }

        localSerializer.ContractResolver = serializer.ContractResolver;
        localSerializer.NullValueHandling = serializer.NullValueHandling;
        localSerializer.DefaultValueHandling = serializer.DefaultValueHandling;

        return (TintSource)obj.ToObject(targetType, localSerializer)!;
    }

    public override void WriteJson(JsonWriter writer, TintSource? value, JsonSerializer serializer)
    {
        throw new NotImplementedException();
    }
}