using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes;

public abstract class RangeDispatchModelType : ItemModelType
{
    public override string Type => "minecraft:range_dispatch";

    [JsonProperty("property")] public abstract string Property { get; }

    [JsonProperty("scale", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public float Scale { get; set; }

    [JsonProperty("entries")] public List<RangeEntry> Entries { get; set; } = [];

    [JsonProperty("fallback")] public required ItemModelType Fallback { get; set; }

    public class RangeEntry
    {
        [JsonProperty("threshold")] public float Threshold { get; set; }
        [JsonProperty("model")] public ItemModelType Model { get; set; }
    }
}