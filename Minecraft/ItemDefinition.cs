using Newtonsoft.Json;
using VaniFine.Minecraft.ModelTypes;

namespace VaniFine.Minecraft;

public class ItemDefinition
{
    [JsonProperty("oversized_in_gui", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public bool OversizedInGui { get; set; }

    [JsonProperty("model")] public ItemModelType Model { get; set; }
}