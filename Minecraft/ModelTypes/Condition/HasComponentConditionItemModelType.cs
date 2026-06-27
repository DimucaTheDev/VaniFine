using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Condition;

public class HasComponentConditionItemModelType : ConditionItemModelType
{
    public override string Property => "minecraft:has_component";

    [JsonProperty("component")] public string Component { get; set; }
    [JsonProperty("ignore_default")] public bool IgnoreDefault { get; set; } = false;
}