using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class CustomModelDataTintSource : TintSource
{
    public override string Type => "minecraft:custom_model_data";

    [JsonProperty("index", DefaultValueHandling = DefaultValueHandling.Ignore)] public int? Index { get; set; } = 0;

    [JsonProperty("default")] public int ColorValue { get; set; }
}