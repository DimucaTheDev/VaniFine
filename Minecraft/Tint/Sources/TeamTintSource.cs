using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class TeamTintSource : TintSource
{
    public override string Type => "minecraft:team";
    
    [JsonProperty("default")] public int ColorValue { get; set; }
}