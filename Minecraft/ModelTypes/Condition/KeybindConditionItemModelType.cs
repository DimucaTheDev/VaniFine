using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Condition;

public class KeybindConditionItemModelType : ConditionItemModelType
{
    public override string Property => "minecraft:keybind_down";

    [JsonProperty("keybind")] public required string KeybindId { get; set; }
}