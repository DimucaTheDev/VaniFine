using Newtonsoft.Json;

namespace VaniFine.Minecraft.ModelTypes.Select;

public class LocalTimeSelect : SelectItemModelType
{
    public override string Property => "minecraft:local_time";

    [JsonProperty("locale", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string? Locale { get; set; }
    
    [JsonProperty("time_zeon", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string? TimeZone { get; set; }
    
    [JsonProperty("pattern")]
    public required string Pattern { get; set; }
}