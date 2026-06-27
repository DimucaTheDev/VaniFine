using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class UseDurationRange : RangeDispatchModelType
{
    public override string Property => "minecraft:use_duration";
    
    [JsonProperty("remaining", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public bool Remaining { get; set; } 
}