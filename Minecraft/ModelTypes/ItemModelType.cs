using Newtonsoft.Json;
using VaniFine.Utils;

namespace VaniFine.Minecraft.ModelTypes;
 
public abstract class ItemModelType
{
    [JsonProperty("type")]
    public abstract string Type { get; } // https://minecraft.wiki/w/Items_model_definition#:~:text=Items%20model,-%5B
}