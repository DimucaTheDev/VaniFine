using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class PotionTintSource : TintSource
{
    public override string Type => "minecraft:potion";
    
    [JsonProperty("default")] public int ColorValue { get; set; }
}