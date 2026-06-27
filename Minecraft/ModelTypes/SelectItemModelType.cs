using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes;

public abstract class SelectItemModelType : ItemModelType
{
    public override string Type => "minecraft:select";

    [JsonProperty("property")] public abstract string Property { get; }
    [JsonProperty("cases")] public List<SelectCaseMatch> Cases { get; set; } = [];
    [JsonProperty("fallback")] public required ItemModelType Fallback { get; set; }
}

public record SelectCaseMatch(
    [property: JsonProperty("when")] object When,
    [property: JsonProperty("model")] ItemModelType ItemModel);