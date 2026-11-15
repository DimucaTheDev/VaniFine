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

public class SelectCaseMatch
{
    [JsonProperty("when")] public object When { get; set; }
    [JsonProperty("model")] public ItemModelType ItemModel { get; set; }
}