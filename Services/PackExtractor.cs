using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Utils;

namespace VaniFine.Services;

public class PackExtractor
{
    public ConvertationContext Context { get; }

    private ZipArchive Zip => Context.Zip;
    private const string MissingPlaceholderPath = "item/vanifine/missing_placeholder";

    private JObject _metaObject;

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
        if (Zip.GetEntry("pack.mcmeta") == null) return false;
        if (!Zip.Entries.Any(s => s.FullName.StartsWith("assets/"))) return false;
        return true;
    }

    public void ProcessMeta()
    {
        var oldMeta = Zip.GetEntryOrThrow("pack.mcmeta").ReadAllText();
        _metaObject = JObject.Parse(oldMeta);
        if (_metaObject["pack"]!["pack_format"] != null)
        {
            var format = _metaObject["pack"]!["pack_format"]!.ToObject<int>();

            const int MinimumSupported = 55;
            if (format < MinimumSupported)
            {
                var newVersion = MinimumSupported;
                Log.Information("Pack version will be updated from {OldPack}({OldGame}) to {New}({NewGame})",
                    format, Context.GetVersionByFormat(format), newVersion, Context.GetVersionByFormat(newVersion));
                _metaObject["pack"]!["pack_format"] = newVersion;
            }

            Context.TargetGameVersion = Context.GetVersionByFormat(Math.Max(format, MinimumSupported));
        }
        else
        {
            var minimum = _metaObject["pack"]!["min_format"]!.ToObject<double>();
            Context.TargetGameVersion = Context.GetVersionByFormat((int)minimum);
        }
        
        Log.Information("Resource pack target version: {Version}", Context.TargetGameVersion);
    }

    public void RegenerateMeta()
    {
        var desc = _metaObject["pack"]!["description"]!;

        if (desc.Type == JTokenType.String)
        {
            _metaObject["pack"]!["description"] = $"\u00A74[VaniFine]\u00A7r {desc}";
        }
        else if (desc.Type == JTokenType.Array)
        {
            var array = (JArray)desc;

            if (array.First is JObject first)
            {
                array.Insert(0, new JObject
                {
                    ["text"] = "[VaniFine] ",
                    ["color"] = "red"
                });
            }
        }

        var newMeta = Path.Combine(Context.ResourcePackDirectory, "pack.mcmeta");
        File.WriteAllText(newMeta, _metaObject.ToString());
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
            if (entry.FullName.Contains("/cit/", StringComparison.OrdinalIgnoreCase) &&
                entry.FullName.EndsWith(".properties"))
                Context.CitConfigEntries.Add(entry);
        }

        Log.Information("Found {Count} CIT configs", Context.CitConfigEntries.Count);
    }

    public void ExtractPackAssets()
    {
        foreach (var entry in Zip.Entries)
        {
            if (entry.IsFolder() || entry.IsMacFile()) continue;
            if (entry.FullName.Equals("pack.mcmeta", StringComparison.OrdinalIgnoreCase)) continue;
            if (entry.FullName.Equals("pack.png", StringComparison.OrdinalIgnoreCase)) continue;
            if (entry.FullName.Contains("/cit/", StringComparison.OrdinalIgnoreCase)) continue;

            var outputFile = Path.Combine(Context.ResourcePackDirectory,
                entry.FullName.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
            entry.ExtractToFile(outputFile, true);
        }

        Log.Information("Extracted base pack assets");
    }

    public enum AssetType
    {
        Texture,
        Model
    }

    private static readonly Dictionary<AssetType, (string Extension, string TypedFolder)> AssetTypeInfo = new()
    {
        [AssetType.Texture] = (".png", "textures"),
        [AssetType.Model] = (".json", "models")
    };

    private static string EnsureExtension(string path, string extension) =>
        path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;

    private static string NormalizeZipPath(string path)
    {
        var stack = new List<string>();
        foreach (var segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".") continue;
            if (segment == "..")
            {
                if (stack.Count > 0) stack.RemoveAt(stack.Count - 1);
                continue;
            }

            stack.Add(segment);
        }

        return string.Join('/', stack);
    }

    public ZipArchiveEntry? ResolveAssetEntry(ZipArchiveEntry citEntry, string declaredValue, AssetType type)
    {
        var (extension, typedFolder) = AssetTypeInfo[type];
        var citDir = citEntry.FullName[..(citEntry.FullName.LastIndexOf('/') + 1)];
        var currentNs = citEntry.FullName.Split('/')[1];

        List<string> candidates;

        if (declaredValue.StartsWith("./") || declaredValue.StartsWith("../"))
        {
            candidates = [EnsureExtension(NormalizeZipPath(citDir + declaredValue), extension)];
        }
        else if (declaredValue.StartsWith("assets/"))
        {
            candidates = [EnsureExtension(declaredValue, extension)];
        }
        else if (declaredValue.Contains(':'))
        {
            var idx = declaredValue.IndexOf(':');
            var ns = declaredValue[..idx];
            var rest = declaredValue[(idx + 1)..];
            candidates =
            [
                EnsureExtension($"assets/{ns}/{rest}", extension),
                EnsureExtension($"assets/{ns}/{typedFolder}/{rest}", extension)
            ];
        }
        else
        {
            candidates =
            [
                EnsureExtension(NormalizeZipPath(citDir + declaredValue), extension),
                EnsureExtension($"assets/{currentNs}/{declaredValue}", extension),
                EnsureExtension($"assets/{currentNs}/{typedFolder}/{declaredValue}", extension)
            ];
        }

        foreach (var candidate in candidates)
        {
            var entry = Zip.GetEntry(candidate);
            if (entry != null) return entry;
        }

        return null;
    }

    public ZipArchiveEntry? ResolveAssumedAsset(ZipArchiveEntry citEntry)
    {
        var citDir = citEntry.FullName[..(citEntry.FullName.LastIndexOf('/') + 1)];
        var baseName = Path.GetFileNameWithoutExtension(citEntry.Name);

        return Zip.GetEntry(citDir + baseName + ".json") ?? Zip.GetEntry(citDir + baseName + ".png");
    }

    private readonly Dictionary<string, string> _extractedAssets = new();
    private readonly Dictionary<string, string> _resourceOutputPaths = new();
    private readonly HashSet<string> _usedDestPaths = new();
    private readonly Dictionary<string, string> _generatedPlainModels = new();

    private static string SanitizeSegment(string segment)
    {
        var lowered = segment.ToLowerInvariant();
        var chars = lowered.Select(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.' ? c : '_').ToArray();
        return new string(chars);
    }

    private (string ResourceId, string OutputPath) PlaceAsset(ZipArchiveEntry sourceEntry, AssetType type)
    {
        if (_extractedAssets.TryGetValue(sourceEntry.FullName, out var cachedId))
            return (cachedId, _resourceOutputPaths[cachedId]);

        var (extension, typedFolder) = AssetTypeInfo[type];
        var ns = sourceEntry.FullName.Split('/')[1];
        var isUnderCit = sourceEntry.FullName.Contains("/cit/", StringComparison.OrdinalIgnoreCase);
        var typedPrefix = $"assets/{ns}/{typedFolder}/";
        var isStandardLocation = sourceEntry.FullName.StartsWith(typedPrefix, StringComparison.OrdinalIgnoreCase);

        string resourceId;
        string outputPath;

        if (!isUnderCit && isStandardLocation)
        {
            var relativePath = sourceEntry.FullName[typedPrefix.Length..];
            var withoutExt = relativePath.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? relativePath[..^extension.Length]
                : relativePath;

            resourceId = $"{ns}:{withoutExt}";
            outputPath = Path.Combine(Context.ResourcePackDirectory,
                sourceEntry.FullName.Replace('/', Path.DirectorySeparatorChar));

            Log.Debug("Referencing standard-location asset {Path} as {Id} (already copied, not isolated)",
                sourceEntry.FullName, resourceId);
        }
        else
        {
            const string citMarker = "/cit/";
            var citIndex = sourceEntry.FullName.IndexOf(citMarker, StringComparison.OrdinalIgnoreCase);
            var relativeToCit = citIndex >= 0
                ? sourceEntry.FullName[(citIndex + citMarker.Length)..]
                : sourceEntry.FullName.Split('/')[^1];

            var withoutExt = relativeToCit.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? relativeToCit[..^extension.Length]
                : relativeToCit;

            var destRelative = string.Join('/', withoutExt.Split('/').Select(SanitizeSegment));

            var isolatedTypedFolder =
                $"{typedFolder}/item";
            var destPath = $"assets/{ns}/{isolatedTypedFolder}/vanifine_cit/{destRelative}{extension}";

            if (!_usedDestPaths.Add(destPath))
            {
                var hash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(sourceEntry.FullName)))[..6]
                    .ToLowerInvariant();
                destRelative = $"{destRelative}_{hash}";
                destPath = $"assets/{ns}/{isolatedTypedFolder}/vanifine_cit/{destRelative}{extension}";
                Log.Warning("Sanitized path collision extracting {Source}, disambiguated to {Dest}",
                    sourceEntry.FullName, destPath);
                _usedDestPaths.Add(destPath);
            }

            outputPath = Path.Combine(Context.ResourcePackDirectory,
                destPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            sourceEntry.ExtractToFile(outputPath, true);

            var resourceIdPrefix = "item/vanifine_cit";
            resourceId = $"{ns}:{resourceIdPrefix}/{destRelative}";

            Log.Information("Extracted CIT asset {Source} -> {Dest}", sourceEntry.FullName, destPath);
        }

        _extractedAssets[sourceEntry.FullName] = resourceId;
        _resourceOutputPaths[resourceId] = outputPath;
        return (resourceId, outputPath);
    }

    public string ExtractCitAsset(ZipArchiveEntry sourceEntry, AssetType type)
    {
        var (resourceId, _) = PlaceAsset(sourceEntry, type);
        if (type == AssetType.Model)
            ResolveChain(resourceId, new HashSet<string>());
        return resourceId;
    }

    public string GeneratePlainItemModel(string textureResourceId)
    {
        if (_generatedPlainModels.TryGetValue(textureResourceId, out var cached))
            return cached;

        var idx = textureResourceId.IndexOf(':');
        var ns = textureResourceId[..idx];
        var path = textureResourceId[(idx + 1)..];
        if (path.StartsWith("item/vanifine_cit/", StringComparison.OrdinalIgnoreCase))
            path = path["item/vanifine_cit/".Length..];

        var destPath = $"assets/{ns}/models/item/vanifine_cit/generated/{path}.json";
        var outputFile = Path.Combine(Context.ResourcePackDirectory,
            destPath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);

        var json = new JObject
        {
            ["parent"] = "minecraft:item/generated",
            ["textures"] = new JObject { ["layer0"] = textureResourceId }
        };
        File.WriteAllText(outputFile, json.ToString(Formatting.Indented));

        var modelResourceId = $"{ns}:item/vanifine_cit/generated/{path}";
        _generatedPlainModels[textureResourceId] = modelResourceId;

        Log.Information("Generated plain model {Dest} for texture {Texture}", destPath, textureResourceId);
        return modelResourceId;
    }

    private static readonly byte[] TransparentPixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private readonly HashSet<string> _writtenPlaceholders = new();

    private void EnsurePlaceholderTexture(string ns, string texturePath)
    {
        var destPath = $"assets/{ns}/textures/{texturePath}.png";
        if (!_writtenPlaceholders.Add(destPath)) return;

        var outputFile = Path.Combine(Context.ResourcePackDirectory,
            destPath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(outputFile)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
        File.WriteAllBytes(outputFile, TransparentPixelPng);
    }

    private static readonly Dictionary<string, HashSet<string>> KnownVanillaParents = new()
    {
        ["minecraft:item/generated"] = ["layer0", "layer1", "layer2", "layer3", "layer4"],
        ["minecraft:builtin/generated"] = ["layer0", "layer1", "layer2", "layer3", "layer4"],
        ["minecraft:item/handheld"] = ["layer0"],
        ["minecraft:item/handheld_rod"] = ["layer0"],
        ["minecraft:builtin/entity"] = []
    };

    private record ChainResult(HashSet<string> Keys, bool Inconclusive);

    private readonly Dictionary<string, ChainResult> _chainCache = new();
    private readonly HashSet<string> _patchedModels = new();

    private static string NormalizeModelId(string raw) => raw.Contains(':') ? raw : $"minecraft:{raw}";

    private ZipArchiveEntry? LookupModelZipEntry(string modelId)
    {
        var idx = modelId.IndexOf(':');
        var ns = modelId[..idx];
        var path = modelId[(idx + 1)..];
        return Zip.GetEntry($"assets/{ns}/models/{path}.json");
    }

    private ChainResult ResolveChain(string modelId, HashSet<string> visited)
    {
        if (_chainCache.TryGetValue(modelId, out var cached)) return cached;

        if (KnownVanillaParents.TryGetValue(modelId, out var builtinKeys))
        {
            var builtinResult = new ChainResult(builtinKeys, false);
            _chainCache[modelId] = builtinResult;
            return builtinResult;
        }

        if (!visited.Add(modelId))
        {
            Log.Warning("Model parent cycle detected at {Model}; texture chain cannot be verified past this point",
                modelId);
            return new ChainResult([], true);
        }

        var sourceEntry = LookupModelZipEntry(modelId);
        if (sourceEntry == null)
        {
            Log.Warning(
                "Model {Model} not found in the pack (unrecognized vanilla builtin or missing file) - " +
                "texture chain cannot be fully verified past this point", modelId);
            var unknown = new ChainResult([], true);
            _chainCache[modelId] = unknown;
            return unknown;
        }

        JObject sourceJson;
        try
        {
            sourceJson = JObject.Parse(sourceEntry.ReadAllText());
        }
        catch (Exception e)
        {
            Log.Warning(e, "Could not parse model {Model} while validating texture chain", modelId);
            var unparsable = new ChainResult([], true);
            _chainCache[modelId] = unparsable;
            return unparsable;
        }

        var ownKeys = (sourceJson["textures"] as JObject)?.Properties().Select(p => p.Name).ToHashSet() ?? [];
        var parentRaw = sourceJson["parent"]?.Value<string>();
        var parentResult = parentRaw != null
            ? ResolveChain(NormalizeModelId(parentRaw), visited)
            : new ChainResult([], false);

        var outputPath = PlaceAsset(sourceEntry, AssetType.Model).OutputPath;
        PatchDanglingTextureRefs(modelId, outputPath, ownKeys, parentResult);

        var combined = new ChainResult(ownKeys.Union(parentResult.Keys).ToHashSet(), parentResult.Inconclusive);
        _chainCache[modelId] = combined;
        return combined;
    }

    private bool TryValidateTextureValue(string modelId, string ns, string context, string value,
        HashSet<string> fullResolvable, bool inconclusive, out string patchedValue)
    {
        patchedValue = value;

        if (value.StartsWith('#'))
        {
            var refName = value[1..];
            if (fullResolvable.Contains(refName)) return false;

            if (inconclusive)
            {
                Log.Warning(
                    "Model {Model} {Context} references '#{Ref}', not declared here, but the " +
                    "parent chain couldn't be fully verified - assuming it resolves",
                    modelId, context, refName);
                return false;
            }

            Log.Warning("Model {Model} {Context} references undeclared texture '#{Ref}'", modelId, context, refName);
            EnsurePlaceholderTexture(ns, MissingPlaceholderPath);
            patchedValue = $"{ns}:{MissingPlaceholderPath}";
            return true;
        }

        var idx = value.IndexOf(':');
        var vNs = idx >= 0 ? value[..idx] : "minecraft";
        var vPath = idx >= 0 ? value[(idx + 1)..] : value;

        if (Zip.GetEntry($"assets/{vNs}/textures/{vPath}.png") != null) return false;

        Log.Warning(
            "Model {Model} {Context} references undefined texture '{Texture}' - injecting a " +
            "transparent placeholder to avoid an atlas conflict", modelId, context, value);
        EnsurePlaceholderTexture(vNs, vPath);
        return false;
    }

    private void PatchDanglingTextureRefs(string modelId, string outputPath, HashSet<string> ownKeys,
        ChainResult parentResult)
    {
        if (!_patchedModels.Add(modelId)) return;

        HashSet<string> fixedTextures = [];

        if (!File.Exists(outputPath))
        {
            Log.Warning(
                "Expected model {Model} to already exist on disk at {Path} - texture chain " +
                "validation requires ExtractPackAssets to run before item generation. Skipping",
                modelId, outputPath);
            return;
        }

        var outputJson = JObject.Parse(File.ReadAllText(outputPath));
        var fullResolvable = ownKeys.Union(parentResult.Keys).ToHashSet();
        var ns = modelId[..modelId.IndexOf(':')];
        var changed = false;

        if (outputJson["textures"] is JObject textures)
        {
            foreach (var prop in textures.Properties().ToList())
            {
                if (prop.Value.Type != JTokenType.String) continue;
                var value = prop.Value.Value<string>()!;

                if (TryValidateTextureValue(modelId, ns, $"texture key '{prop.Name}'", value,
                        fullResolvable, parentResult.Inconclusive, out var patched))
                {
                    textures[prop.Name] = patched;
                    changed = true;
                }
            }
        }

        if (outputJson["elements"] is JArray elements)
        {
            foreach (var element in elements.OfType<JObject>())
            {
                if (element["faces"] is not JObject faces) continue;

                foreach (var facePair in faces.Properties().ToList())
                {
                    if (facePair.Value is not JObject face) continue;
                    if (face["texture"] is not { Type: JTokenType.String } textureToken) continue;

                    var value = textureToken.Value<string>()!;
                    if (fixedTextures.Add(value) && TryValidateTextureValue(modelId, ns,
                            $"face '{facePair.Name}' texture", value,
                            fullResolvable, parentResult.Inconclusive, out var patched))
                    {
                        outputJson["textures"]![value.TrimStart('#')] = MissingPlaceholderPath;
                        changed = true;
                    }
                }
            }
        }

        if (changed)
            File.WriteAllText(outputPath, outputJson.ToString());

        Log.Debug(
            "Validated texture chain for model {Model} ({KeyCount} resolvable keys, inconclusive={Inconclusive})",
            modelId, fullResolvable.Count, parentResult.Inconclusive);
    }
}