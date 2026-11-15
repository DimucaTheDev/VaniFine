using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class MapColorTintSource : TintSource
{
    public override string Type => "minecraft:map_color";
    
    [JsonProperty("default")] public int ColorValue { get; set; }
}