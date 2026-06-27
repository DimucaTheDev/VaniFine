using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class DamageRange : RangeDispatchModelType
{
    public override string Property => "minecraft:damage";
    
    [JsonProperty("normalize", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public bool Normalize { get; set; } = true;
}