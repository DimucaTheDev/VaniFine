using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class TimeRange : RangeDispatchModelType
{
    public override string Property => "minecraft:time";

    [JsonProperty("source")]
    public required string Source { get; set; }

    [JsonProperty("wobble", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public bool Wobble { get; set; } = true;
}