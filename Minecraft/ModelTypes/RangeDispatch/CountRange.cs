using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class CountRange : RangeDispatchModelType
{
    public override string Property => "minecraft:count";

    [JsonProperty("normalize", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public bool Normalize { get; set; } = true;
}