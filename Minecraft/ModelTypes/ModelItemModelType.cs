using Newtonsoft.Json;
using VaniFine.Minecraft.Tint;

namespace VaniFine.Minecraft.ModelTypes;

public class ModelItemModelType : ItemModelType // yeah this name sucks
{
    public override string Type => "minecraft:model";

    [JsonProperty("model")] public required string ModelId { get; set; }

    [JsonProperty("tints", NullValueHandling = NullValueHandling.Ignore)]
    public List<TintSource>? TintSources { get; set; }
}