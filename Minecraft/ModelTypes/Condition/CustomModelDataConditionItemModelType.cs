using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Condition;

public class CustomModelDataConditionItemModelType : ConditionItemModelType
{
    public override string Property => "minecraft:custom_model_data";

    [JsonProperty("index")] public int Index { get; set; } = 0;
}