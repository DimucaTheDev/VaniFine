using System.IO.Compression;
using Serilog;
using VaniFine.Minecraft;
using VaniFine.Services;

namespace VaniFine;

public class ConvertationContext
{
    public string ResourcePackPath { get; set; }
    public string ResourcePackDirectory { get; set; }
    public ZipArchive Zip { get; set; }
    public List<ZipArchiveEntry> CitConfigEntries = [];
    public List<CitParser.CitProperties> CitConfigs = [];
    public Dictionary<string, List<CitParser.CitProperties>> ItemConfigs { get; set; }
    public Dictionary<CitParser.Item, ItemDefinition> ItemDefinitions { get; set; } = [];
    public string TargetGameVersion { get; set; }
    public Dictionary<int, string> VersionMap { [Obsolete($"Use {nameof(GetVersionByFormat)} instead")]get; set; } = [];

    public string GetVersionByFormat(int format)
    {
        #pragma warning disable CS0618
        if (VersionMap.TryGetValue(format, out var value)) return value;
        return $"prior to {VersionMap.MinBy(s => s.Key).Value}";
        #pragma warning restore
    }
}