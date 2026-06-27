using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Select;

public class CustomModelDataSelect : SelectItemModelType
{
    public override string Property => "minecraft:custom_model_data";

    [JsonProperty("index", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public int Index { get; set; }
}