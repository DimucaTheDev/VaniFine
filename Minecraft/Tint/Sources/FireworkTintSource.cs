using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint.Sources;

public class FireworkTintSource : TintSource
{
    public override string Type => "minecraft:firework";

    [JsonProperty("default")] public int ColorValue { get; set; }
}