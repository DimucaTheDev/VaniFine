using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Minecraft;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.ModelTypes.RangeDispatch;
using VaniFine.Minecraft.ModelTypes.Select;
using VaniFine.Properties;
using VaniFine.Utils;

namespace VaniFine.Services
{
    public class ItemGenerator(ConvertationContext context, PackExtractor extractor, HttpService http)
    {
        private JObject? _vanillaItemsRoot = null;

        public void BuildAll()
        {
            foreach (var item in context.ItemConfigs)
            {
                BuildItem(item.Key, item.Value);
            }
        }

        public void WriteAll()
        {
            foreach (var def in context.ItemDefinitions)
            {
                var path = Path.Combine(context.ResourcePackDirectory, "assets",
                    def.Key.Namespace, "items", def.Key.Id + ".json");

                Log.Information("Serializing item {Item} -> {Path}", def.Key,
                    Path.GetRelativePath(context.ResourcePackDirectory, path));

                var data = SerializeWithLargeStack(def.Value);

                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, data);
            }
        }

        private static string SerializeWithLargeStack(object value)
        {
            string? result = null;
            Exception? error = null;

            var thread = new Thread(() =>
            {
                try
                {
                    result = JsonConvert.SerializeObject(value, Formatting.Indented);
                }
                catch (Exception e)
                {
                    error = e;
                }
            }, 256 * 1024 * 1024);

            thread.Start();
            thread.Join();

            if (error != null)
            {
                Log.Error(error, "Error occurred during item serialization. Skip");
            }

            return result!;
        }

        private static readonly System.Text.RegularExpressions.Regex SimpleAlternationRegex =
            new(@"^\^?(?<pre>[^()|^$]*)\((?<alts>[^()]+)\)(?<post>[^()|^$]*)\$?$");

        private static string? TryDecodeRegexLiteralAlt(string alt)
        {
            var sb = new System.Text.StringBuilder(alt.Length);
            for (int i = 0; i < alt.Length; i++)
            {
                char c = alt[i];

                if (c == '\\' && i + 1 < alt.Length)
                {
                    char next = alt[i + 1];
                    if (next == 'u' && i + 5 < alt.Length &&
                        Uri.IsHexDigit(alt[i + 2]) && Uri.IsHexDigit(alt[i + 3]) &&
                        Uri.IsHexDigit(alt[i + 4]) && Uri.IsHexDigit(alt[i + 5]))
                    {
                        sb.Append((char)Convert.ToInt32(alt.Substring(i + 2, 4), 16));
                        i += 5;
                        continue;
                    }

                    if ("\\.[]{}()+*?^$|".IndexOf(next) != -1)
                    {
                        sb.Append(next);
                        i++;
                        continue;
                    }

                    return null;
                }

                if (".[]{}()+*?^$|".IndexOf(c) != -1)
                    return null;

                sb.Append(c);
            }

            return sb.ToString();
        }

        private List<string>? ParseNbtMatchValue(string raw, out bool caseInsensitive)
        {
            caseInsensitive = false;
            string body = raw;
            bool isPattern = false, isRegex = false;

            foreach (var (prefix, isRe, isCi) in new (string, bool, bool)[]
                     {
                         ("iregex:", true, true),
                         ("regex:", true, false),
                         ("ipattern:", false, true),
                         ("pattern:", false, false)
                     })
            {
                if (!raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                body = raw[prefix.Length..];
                isRegex = isRe;
                isPattern = !isRe;
                caseInsensitive = isCi;
                break;
            }

            if (!isPattern && !isRegex)
                return [body];

            if (isPattern)
                return body.Contains('*') || body.Contains('?') ? null : [body];

            var match = SimpleAlternationRegex.Match(body);
            if (!match.Success)
                return null;

            var pre = TryDecodeRegexLiteralAlt(match.Groups["pre"].Value);
            var post = TryDecodeRegexLiteralAlt(match.Groups["post"].Value);
            if (pre is null || post is null)
                return null;

            var alts = match.Groups["alts"].Value.Split('|');
            var decoded = alts.Select(TryDecodeRegexLiteralAlt).ToList();
            if (decoded.Any(a => a is null))
                return null;

            return decoded.Select(a => pre + a + post).ToList()!;
        }

        private void BuildItem(string itemId, List<CitParser.CitProperties> cit)
        {
            var item = CitParser.Item.Parse(itemId);

            ItemModelType baseModel = GetDefaultFallback(item);

            var orderedConfigs = cit
                .OrderBy(c => c.Weight ?? 0)
                .ThenBy(c => c.Entry.Name, StringComparer.Ordinal)
                .Select(PreprocessComponents)
                .ToList();

            ItemModelType fallback = baseModel;

            foreach (var config in orderedConfigs)
            {
                var chain = ResolveLeafModel(config, item);

                if (config.Damage is { } damage)
                    chain = WrapDamage(damage, chain, fallback);

                if (config.Components is { Count: > 0 })
                {
                    var predicates = config.Components.Select(kv => (kv.Key, kv.Value)).ToList();
                    var ownChain = BuildOwnComponentChain(predicates, chain, fallback);
                    chain = MergeChainIntoFallback(ownChain, fallback, fallback);
                }

                if (config.Hand is not null)
                    Log.Warning("Config {Path} uses 'hand' filter, which is not supported yet. Ignoring predicate",
                        config.Entry.FullName);

                if (config.StackSize is not null)
                    Log.Warning("Config {Path} uses 'stackSize' filter, which is not supported yet. Ignoring predicate",
                        config.Entry.FullName);

                if (config.DamageMask is not null)
                    Log.Warning(
                        "Config {Path} uses legacy 'damageMask' filter, which is not supported. Ignoring predicate",
                        config.Entry.FullName);

                if ((config.Enchantments?.Count ?? 0) > 0 || config.EnchantmentLevels is not null)
                {
                    Log.Warning(
                        "Config {Path} uses enchantments/enchantmentLevels filter, which cannot be expressed " +
                        "in vanilla item models. Predicate dropped, config will over-match",
                        config.Entry.FullName);
                }

                fallback = chain;
            }

            context.ItemDefinitions[item] = new ItemDefinition { Model = fallback };

            Log.Information("Item built: {Item}", item);
        }

        private ItemModelType GetDefaultFallback(CitParser.Item item)
        {
            if (item.Namespace == "minecraft")
            {
                if (_vanillaItemsRoot == null)
                {
                    var json = http.GetString(
                                   $"https://raw.githubusercontent.com/InventivetalentDev/minecraft-assets/refs/heads/{context.TargetGameVersion}/assets/minecraft/items/_all.json")
                               ?? Resources.AllItems;
                    _vanillaItemsRoot = JObject.Parse(json);
                }

                if (_vanillaItemsRoot.TryGetValue(item.Id, out var itemJson))
                {
                    var settings = new JsonSerializerSettings();
                    settings.Converters.Add(new ItemModelTypeConverter(ItemModelRegistry.Models));
                    settings.Converters.Add(new TintSourceConverter(TintSourceRegistry.Types));

                    var model = JsonConvert.DeserializeObject<ItemModelType>(itemJson["model"]!.ToString(), settings)!;
                    return model;
                }

                Log.Warning(
                    "Default vanilla item({Item}) definition was not found in dictionary. Using default one.", item);
            }

            return new ModelItemModelType { ModelId = $"{item.Namespace}:item/{item.Id}" };
        }

        private ItemModelType WrapDamage(CitParser.DamageFilter filter, ItemModelType onTrue, ItemModelType onFalse)
        {
            if (filter.Min is null && filter.Max is null)
            {
                Log.Warning("Damage filter has no usable bounds, treating as always-match");
                return onTrue;
            }

            float Norm(int v) => filter.IsPercentage ? v / 100f : v;

            var entries = new List<RangeDispatchModelType.RangeEntry>
            {
                new() { Threshold = Norm(filter.Min ?? 0), Model = onTrue }
            };

            if (filter.Max is int max)
                entries.Add(new RangeDispatchModelType.RangeEntry { Threshold = Norm(max + 1), Model = onFalse });

            return new DamageRange
            {
                Normalize = filter.IsPercentage,
                Entries = entries,
                Fallback = onFalse
            };
        }

        private ItemModelType BuildOwnComponentChain(List<(string Component, object Value)> predicates,
            ItemModelType leaf, ItemModelType fallback)
        {
            ItemModelType chain = leaf;

            foreach (var (component, value) in predicates.OrderBy(p => p.Component, StringComparer.Ordinal))
            {
                List<object> values = value switch
                {
                    List<string> list => list.Distinct().Cast<object>().ToList(),
                    _ => [value]
                };

                chain = new ComponentSelect
                {
                    ComponentId = component,
                    Cases = values.Select(v => new SelectCaseMatch { When = v, ItemModel = chain }).ToList(),
                    Fallback = fallback
                };
            }

            return chain;
        }

        private ItemModelType MergeChainIntoFallback(ItemModelType newChain, ItemModelType existingFallback,
            ItemModelType staleFallback)
        {
            if (newChain is not ComponentSelect newSelect)
                return newChain;

            if (existingFallback is not ComponentSelect existingSelect ||
                existingSelect.ComponentId != newSelect.ComponentId)
            {
                return RewriteFallback(newSelect, staleFallback, existingFallback);
            }

            var mergedCases = existingSelect.Cases.ToList();

            foreach (var newCase in newSelect.Cases)
            {
                var matchIdx = mergedCases.FindIndex(c => Equals(c.When, newCase.When));
                if (matchIdx >= 0)
                {
                    var merged = MergeChainIntoFallback(newCase.ItemModel, mergedCases[matchIdx].ItemModel,
                        staleFallback);
                    mergedCases[matchIdx] = new SelectCaseMatch { When = newCase.When, ItemModel = merged };
                }
                else
                {
                    var corrected = RewriteFallback(newCase.ItemModel, staleFallback, existingSelect.Fallback);
                    mergedCases.Insert(0, new SelectCaseMatch { When = newCase.When, ItemModel = corrected });
                }
            }

            return new ComponentSelect
            {
                ComponentId = existingSelect.ComponentId,
                Cases = mergedCases,
                Fallback = existingSelect.Fallback
            };
        }

        private ItemModelType RewriteFallback(ItemModelType node, ItemModelType from, ItemModelType to)
        {
            if (node is not ComponentSelect select)
                return node;

            var newCases = select.Cases
                .Select(c => new SelectCaseMatch { When = c.When, ItemModel = RewriteFallback(c.ItemModel, from, to) })
                .ToList();

            return new ComponentSelect
            {
                ComponentId = select.ComponentId,
                Cases = newCases,
                Fallback = ReferenceEquals(select.Fallback, from) ? to : select.Fallback
            };
        }

        private ItemModelType ResolveLeafModel(CitParser.CitProperties config, CitParser.Item item)
        {
            if (config.LayerTextures is { Count: > 0 } || config.ModelStates is { Count: > 0 })
                Log.Warning(
                    "Config {Path} uses layered textures / model states, which are not supported yet. " +
                    "Falling back to plain texture/model resolution", config.Entry.FullName);

            if (config.Model is not null)
            {
                var modelEntry = extractor.ResolveAssetEntry(config.Entry, config.Model, PackExtractor.AssetType.Model);
                if (modelEntry is not null)
                {
                    var resourceId = extractor.ExtractCitAsset(modelEntry, PackExtractor.AssetType.Model);
                    return new ModelItemModelType { ModelId = resourceId };
                }

                Log.Warning(
                    "Config {Path} declares model '{Model}' but it could not be resolved to any file in the pack",
                    config.Entry.FullName, config.Model);
            }

            if (config.Texture is not null)
            {
                var textureEntry =
                    extractor.ResolveAssetEntry(config.Entry, config.Texture, PackExtractor.AssetType.Texture);
                if (textureEntry is not null)
                {
                    var textureId = extractor.ExtractCitAsset(textureEntry, PackExtractor.AssetType.Texture);
                    var modelId = extractor.GeneratePlainItemModel(textureId);
                    return new ModelItemModelType { ModelId = modelId };
                }

                Log.Warning(
                    "Config {Path} declares texture '{Texture}' but it could not be resolved to any file in the pack",
                    config.Entry.FullName, config.Texture);
            }

            if (config.Model is null && config.Texture is null)
            {
                var assumedEntry = extractor.ResolveAssumedAsset(config.Entry);
                if (assumedEntry is not null)
                {
                    var isModel = assumedEntry.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
                    var type = isModel ? PackExtractor.AssetType.Model : PackExtractor.AssetType.Texture;
                    var resourceId = extractor.ExtractCitAsset(assumedEntry, type);

                    return isModel
                        ? new ModelItemModelType { ModelId = resourceId }
                        : new ModelItemModelType { ModelId = extractor.GeneratePlainItemModel(resourceId) };
                }
            }

            Log.Warning("Config {Path} has no resolvable texture/model; predicate will resolve to default appearance",
                config.Entry.FullName);
            return new ModelItemModelType { ModelId = $"{item.Namespace}:item/{item.Id}" };
        }

        private CitParser.CitProperties PreprocessComponents(CitParser.CitProperties cit)
        {
            if ((cit.CitNbts?.Any() ?? false) && (cit.CitComponents?.Any() ?? false))
            {
                Log.Warning("Config {Path} contains both NBT and Component conditionals. NBTs will be ignored",
                    cit.Entry.FullName);
                cit.CitNbts = [];
            }

            if (cit.CitNbts?.Count > 0 && cit.CitComponents?.Count == 0)
            {
                foreach (var (key, value) in cit.CitNbts)
                {
                    var nbtKey = key.Replace("nbt.", "", StringComparison.OrdinalIgnoreCase);
                    var component = "minecraft:" + nbtKey switch
                    {
                        "Damage" => "damage",
                        "Unbreakable" => "unbreakable",
                        "RepairCost" => "repair_cost",
                        "Trim" => "trim",
                        "display.Name" => "custom_name",
                        "display.Lore" => "lore",
                        "display.Color" => "dyed_color.rgb",
                        "Enchantments" => "enchantments.levels",
                        var k when k.StartsWith("Enchantments.") => "enchantments.levels." + k[13..],
                        "StoredEnchantments" => "stored_enchantments.levels",
                        var k when k.StartsWith("StoredEnchantments.") => "stored_enchantments.levels." + k[19..],
                        "Potion" => "potion_contents.potion",
                        "CustomPotionColor" => "potion_contents.custom_color",
                        "CustomPotionEffects" => "potion_contents.custom_effects",
                        "pages" => "writable_book_content.pages",
                        "filtered_pages" => "written_book_content.pages",
                        "title" => "written_book_content.title",
                        "author" => "written_book_content.author",
                        "generation" => "written_book_content.generation",
                        "AttributeModifiers" => "attribute_modifiers.modifiers",
                        "CanDestroy" => "can_break.blocks",
                        "CanPlaceOn" => "can_place_on.blocks",
                        "SkullOwner" => "profile",
                        "ChargedProjectiles" => "charged_projectiles",
                        "Charged" => "charged_projectiles",
                        "Explosion" => "firework_explosion",
                        "Fireworks" => "fireworks",
                        "BucketVariantTag" => "bucket_entity_data",
                        "EntityTag" => "entity_data",
                        "effects" => "suspicious_stew_effects",
                        "map" => "map_id",
                        "map_color" => "map_decorations",
                        var k when k.StartsWith("BlockEntityTag.Items") => "container" + k[20..],
                        var k when k.StartsWith("BlockEntityTag.Patterns") => "banner_patterns" + k[23..],
                        var k when k.StartsWith("BlockEntityTag.") => "custom_data." + k[15..],
                        "BlockEntityTag.Base" => "base_color",
                        var k when k.StartsWith("Items") => "bundle_contents" + k[5..],
                        _ => $"custom_data.{nbtKey}"
                    };

                    if (component.StartsWith("custom_data.", StringComparison.OrdinalIgnoreCase))
                        Log.Warning("Unknown NBT tag {Key} will be converted to {Component}", key, component);

                    var rawValue = (string)value;
                    var matchValues = ParseNbtMatchValue(rawValue, out bool caseInsensitive);
                    if (matchValues is null)
                    {
                        Log.Warning(
                            "Config {Path}: nbt match {Key}={Value} uses a pattern/regex too complex to " +
                            "convert. Predicate dropped, config will over-match",
                            cit.Entry.FullName, key, rawValue);
                        continue;
                    }

                    if (caseInsensitive)
                        Log.Warning(
                            "Config {Path}: nbt match {Key} requested case-insensitive matching, but " +
                            "vanilla component select is case-sensitive. Matching case-sensitively as a best effort",
                            cit.Entry.FullName, key);

                    object storedValue = matchValues.Count == 1 ? matchValues[0] : matchValues;
                    cit.CitComponents.Add(component, storedValue);
                }

                cit.CitNbts = [];
            }

            if (cit.CitComponents?.Count > 0)
            {
                foreach (var (component, value) in cit.CitComponents)
                {
                    var com = component.IndexOf(':') > -1 ? component[(component.IndexOf(':') + 1)..] : component;
                    switch (com, cit.Items!.First().ToString())
                    {
                        case ("entity_data.variant", "minecraft:painting"):
                            cit.Components["minecraft:painting/variant"] = value;
                            break;
                        case ("bucket_entity_data.BucketVariantTag", "minecraft:tropical_fish_bucket"):
                            var fish = new TropicalFishInfo(int.Parse(value.ToString()!));
                            cit.Components["minecraft:tropical_fish/pattern_color"] = fish.PatternColor;
                            cit.Components["minecraft:tropical_fish/base_color"] = fish.BaseColor;
                            cit.Components["minecraft:tropical_fish/pattern"] = fish.Pattern;
                            break;
                        case ("potion_contents.potion",
                            "minecraft:potion" or "minecraft:splash_potion" or "minecraft:lingering_potion"):
                            cit.Components["minecraft:potion_contents"] = new
                            {
                                potion = (CitParser.Item.Parse(value.ToString()!).Id is "empty")
                                    ? "minecraft:water"
                                    : value
                            };
                            break;
                        case ("custom_data.Trim.pattern", _):
                            cit.Components.TryAdd("minecraft:trim", new Dictionary<string, object>());
                            (cit.Components["minecraft:trim"] as Dictionary<string, object>)!["pattern"] = value;
                            break;
                        case ("custom_data.Trim.material", _):
                            cit.Components.TryAdd("minecraft:trim", new Dictionary<string, object>());
                            (cit.Components["minecraft:trim"] as Dictionary<string, object>)!["material"] = value;
                            break;
                        case ("bucket_entity_data.Variant", "minecraft:axolotl_bucket"):
                            cit.Components["minecraft:axolotl/variant"] = value switch
                            {
                                "0" => "lucy",
                                "1" => "wild",
                                "2" => "gold",
                                "3" => "cyan",
                                "4" => "blue",
                                _ => value
                            };
                            break;
                        default:
                            cit.Components[component] = value;
                            break;
                    }
                }
            }

            return cit;
        }
    }
}