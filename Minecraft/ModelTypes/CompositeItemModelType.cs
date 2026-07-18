using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes;

public class CompositeItemModelType : ItemModelType
{
    public override string Type => "minecraft:composite";

    [JsonProperty("models")]
    public List<ItemModelType> Models { get; set; }
}