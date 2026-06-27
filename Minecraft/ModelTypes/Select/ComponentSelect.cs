using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Select;

public class ComponentSelect : SelectItemModelType
{
    public override string Property => "minecraft:component";

    [JsonProperty("component")]
    public required string ComponentId { get; set; }
}