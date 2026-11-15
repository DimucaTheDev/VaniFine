using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VaniFine.Minecraft.ModelTypes;

namespace VaniFine.Utils;

public sealed class ItemModelTypeConverter(IReadOnlyDictionary<(string Type, string? Property), Type> models)
    : JsonConverter<ItemModelType>
{
    public override ItemModelType? ReadJson(
        JsonReader reader,
        Type objectType,
        ItemModelType? existingValue,
        bool hasExistingValue,
        JsonSerializer serializer)
    {
        if (reader.TokenType == JsonToken.Null)
            return null;

        JObject obj = JObject.Load(reader);

        string? type = obj["type"]?.Value<string>();

        if (type is null)
            throw new JsonSerializationException("Item model type is missing 'type' property.");

        string? property = obj["property"]?.Value<string>();

        if (!models.TryGetValue((type, property), out Type? targetType))
        {
            throw new JsonSerializationException(
                $"Unknown item model type '{type}' with property '{property}'.");
        }

        object instance = Activator.CreateInstance(targetType)
                          ?? throw new JsonSerializationException(
                              $"Cannot create '{targetType.Name}'.");

        using var objectReader = obj.CreateReader();

        // Здесь serializer уже может использовать ItemModelTypeConverter
        // для вложенных ItemModelType
        serializer.Populate(objectReader, instance);

        return (ItemModelType)instance;
    }

    public override void WriteJson(
        JsonWriter writer,
        ItemModelType? value,
        JsonSerializer serializer)
    {
        throw new NotImplementedException();
    }
}