using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class GrassTintSource : TintSource
{
    public override string Type => "minecraft:grass";

    [JsonProperty("temperature")]
    public float Temperature { get; set; }
    
    [JsonProperty("downfall")]
    public float Downfall { get; set; }
}
