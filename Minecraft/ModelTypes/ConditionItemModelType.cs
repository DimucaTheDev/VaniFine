using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes;

public abstract class ConditionItemModelType : ItemModelType
{
    public override string Type => "minecraft:condition";

    [JsonProperty("property")] public abstract string Property { get; }

    [JsonProperty("on_true")] public required ItemModelType OnTrue { get; set; }
    [JsonProperty("on_false")] public required ItemModelType OnFalse { get; set; }
}