using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.RangeDispatch;

public class CustomModelDataRange : RangeDispatchModelType
{
    public override string Property => "minecraft:custom_model_data";
    
    [JsonProperty("index", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public int Index { get; set; }
}