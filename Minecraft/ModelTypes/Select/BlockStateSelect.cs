using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Select;

public class BlockStateSelect : SelectItemModelType
{
    public override string Property => "minecraft:block_state";
    
    [JsonProperty("block_state_property")]
    public string BlocStateProperty { get; set; }
}