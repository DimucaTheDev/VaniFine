using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class CycleRange : RangeDispatchModelType
{
    public override string Property => "minecraft:use_cycle";

    [JsonProperty("period", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public float Period { get; set; } = 1.0f;
}