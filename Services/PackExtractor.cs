using System.IO.Compression;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Extensions;

namespace VaniFine.Services;

public class PackExtractor
{
    public ConvertationContext Context { get; }

    private ZipArchive Zip => Context.Zip;

    public PackExtractor(ConvertationContext context)
    {
        Context = context;
        try
        {
            Context.Zip = ZipFile.OpenRead(context.ResourcePackPath);
        }
        catch (Exception e)
        {
            throw new Exception($"Failed to open zip file {context.ResourcePackPath}", e);
        }
    }

    public bool ValidatePack()
    {
        if (Zip.GetEntry("pack.mcmeta") == null)
        {
            return false;
        }

        if (Zip.GetEntry("assets/") == null)
        {
            return false;
        }

        return true;
    }

    public void RegenerateMeta()
    {
        var oldMeta = Zip.GetEntryOrThrow("pack.mcmeta").ReadAllText();
        var jObject = JObject.Parse(oldMeta);
        jObject["pack"]!["description"] = $"\u00A74[VaniFine]\u00A7r {jObject["pack"]!["description"]}";

        var newMeta = Path.Combine(Context.ResourcePackDirectory, "pack.mcmeta");

        File.WriteAllText(newMeta, jObject.ToString());
        Log.Information("Created pack meta");
    }

    public void ExtractIcon()
    {
        var icon = Zip.GetEntry("pack.png");
        if (icon == null)
        {
            Log.Warning("Could not find pack.png");
            return;
        }

        icon.ExtractToFile(Path.Combine(Context.ResourcePackDirectory, "pack.png"), true);
        Log.Information("Extracted pack icon");
    }

    public void FindCitConfigs()
    {
        Context.CitConfigEntries = [];
        foreach (var entry in Zip.Entries)
        {
            if (entry.IsFolder() || entry.IsMacFile()) continue;
            if (entry.FullName.Contains("/cit/") && entry.FullName.EndsWith(".properties"))
                Context.CitConfigEntries.Add(entry);
        }
        Log.Information("Found {Count} CIT configs", Context.CitConfigEntries.Count);
    }
}