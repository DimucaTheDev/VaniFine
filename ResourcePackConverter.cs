using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Properties;
using VaniFine.Services;

namespace VaniFine;

public class ResourcePackConverter(
    ConvertationContext context,
    PackExtractor extractor,
    CitParser parser,
    ItemGenerator generator,
    HttpService httpService)
{
    public void ConvertPack()
    {
        Log.Information("Selected pack: {Path}", context.ResourcePackPath);

        if (!extractor.ValidatePack())
            throw new("Specified zip is not a resource pack! Are you sure its valid?");

        var rpDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft",
            "resourcepacks", $"VF_{Path.GetFileNameWithoutExtension(context.ResourcePackPath)}");
        context.ResourcePackDirectory = rpDir;

        var versionMapJson = httpService.GetString("https://vf.cmdev.pw/map") ?? Resources.VersionMap;
        var versionMap = JObject.Parse(versionMapJson);

        context.VersionMap = JsonConvert
            .DeserializeObject<Dictionary<string, int>>(versionMap.ToString())!
            .GroupBy(x => x.Value)
            .ToDictionary(x => x.Key, x => x.MaxBy(v => v.Key).Key);

        Directory.CreateDirectory(rpDir);
        Log.Information("Created directory: {Path}", rpDir);

        // #1 create meta and extract icon
        extractor.ProcessMeta();
        extractor.RegenerateMeta();
        extractor.ExtractIcon();
        extractor.ExtractPackAssets();

        // #2 find
        extractor.FindCitConfigs();

        // #3 parse
        parser.ParseAllProperties();
        parser.GroupItems();

        // #4 build
        generator.BuildAll();

        // #5 write...
        generator.WriteAll();
    }
}