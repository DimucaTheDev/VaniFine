using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class CompassRange : RangeDispatchModelType
{
    public override string Property => "minecraft:compass";

    [JsonProperty("target")] public required string Target { get; set; }
    [JsonProperty("wobble", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool Wobble { get; set; } = true;
}