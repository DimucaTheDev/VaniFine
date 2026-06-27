using Newtonsoft.Json;

namespace VaniFine.Minecraft.Tint;

public abstract class TintSource
{
    [JsonProperty("type")]
    public abstract string Type { get; }
}