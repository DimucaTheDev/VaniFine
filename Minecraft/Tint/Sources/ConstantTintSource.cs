using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class ConstantTintSource : TintSource
{
    public override string Type => "minecraft:constant";
    
    [JsonProperty("value")]
    public int ColorValue { get; set; }
}