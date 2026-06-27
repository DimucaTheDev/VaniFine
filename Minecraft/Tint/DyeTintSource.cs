using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint;

public class DyeTintSource : TintSource
{
    public override string Type => "minecraft:dye";
    
    [JsonProperty("default")]
    public int ColorValue { get; set; } 
}