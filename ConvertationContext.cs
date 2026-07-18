using System.IO.Compression;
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
}