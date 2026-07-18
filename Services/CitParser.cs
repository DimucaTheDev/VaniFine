using System.IO.Compression;
using Serilog;
using VaniFine.Extensions;

namespace VaniFine.Services;

public class CitParser(ConvertationContext context)
{
    private ConvertationContext _context = context;

    public void ParseAllProperties()
    {
        foreach (var entry in _context.CitConfigEntries)
        {
            var properties = new CitProperties { Entry = entry };
            var text = entry.ReadAllText();

            var lines = text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => !l.StartsWith("#") && !l.StartsWith("!") && l.Contains('='));

            foreach (var line in lines)
            {
                int separatorIndex = line.IndexOf('=');
                if (separatorIndex == -1) continue;

                string key = line[..separatorIndex].Trim();
                string value = line[(separatorIndex + 1)..].Trim();

                if (key.Equals("type", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Type = Enum.Parse<PropertiesType>(value, true);
                    continue;
                }

                if (key.Equals("weight", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Weight = int.TryParse(value, out int w) ? w : 0;
                    continue;
                }

                if (key.Equals("items", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("matchItems", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Items = value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Item.Parse)
                        .ToList();
                    continue;
                }

                if (key.Equals("hand", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Hand = Enum.Parse<PlayerHand>(value, true);
                    continue;
                }

                if (key.Equals("stackSize", StringComparison.OrdinalIgnoreCase))
                {
                    properties.StackSize = ParseRange(value);
                    continue;
                }

                if (key.Equals("enchantmentLevels", StringComparison.OrdinalIgnoreCase))
                {
                    properties.EnchantmentLevels = ParseRange(value);
                    continue;
                }

                if (key.Equals("enchantments", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("enchantmentIDs", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Enchantments = value.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
                    continue;
                }

                if (key.Equals("damage", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Damage = ParseDamageFilter(value);
                    continue;
                }

                if (key.Equals("texture", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Texture = value;
                    continue;
                }

                if (key.StartsWith("texture.", StringComparison.OrdinalIgnoreCase))
                {
                    properties.LayerTextures ??= new();
                    string layerName = key["texture.".Length..];
                    properties.LayerTextures[layerName] = value;
                    continue;
                }

                if (key.Equals("model", StringComparison.OrdinalIgnoreCase))
                {
                    properties.Model = value;
                    continue;
                }

                if (key.StartsWith("model.", StringComparison.OrdinalIgnoreCase))
                {
                    properties.ModelStates ??= new();
                    string stateName = key["model.".Length..];
                    properties.ModelStates[stateName] = value;
                    continue;
                }

                if (key.StartsWith("nbt.", StringComparison.OrdinalIgnoreCase))
                {
                    properties.CitNbts ??= new();
                    properties.CitNbts[key] = value;
                    continue;
                }

                if (key.StartsWith("components.", StringComparison.OrdinalIgnoreCase))
                {
                    key = key.Replace("components.", string.Empty);
                    key = key.Replace("\\", string.Empty);
                    properties.CitComponents ??= new();
                    properties.CitComponents[key] = value;
                    continue;
                }
            }

            if (properties.Items == null || properties.Items.Count == 0)
            {
                string fileName = Path.GetFileNameWithoutExtension(entry.Name).ToLower();
                string ns = entry.FullName.Split(['\\', '/'])[1];
                var item = new Item(ns, fileName);
                properties.Items = [item];
                Log.Warning("Config {Path} doesnt specify an item. Will use {Item} instead", entry.FullName, item);
            }

            _context.CitConfigs.Add(properties);

            Log.Information("Parsed properties: {Path}", entry.FullName);
        }
    }

    public void GroupItems()
    {
        _context.ItemConfigs = _context.CitConfigs
            .Where(config => config.Items != null)
            .SelectMany(config => config.Items!.Select(itemId => new { ItemId = itemId.ToString(), Config = config }))
            .GroupBy(pair => pair.ItemId)
            .ToDictionary(group => group.Key, group =>
            {
                Log.Information("Total {Count} configs for item {Item}", group.Count(), group.Key);
                return group.Select(p => p.Config).ToList();
            });
    }

    private Range ParseRange(string value)
    {
        if (!value.Contains('-'))
        {
            if (int.TryParse(value, out int exact))
                return new Range(exact, exact);
            return new Range(0, int.MaxValue);
        }

        var parts = value.Split('-');
        int min = int.TryParse(parts[0], out int rMin) ? rMin : 0;

        int max = (parts.Length > 1 && int.TryParse(parts[1], out int rMax)) ? rMax : int.MaxValue;

        return new Range(min, max);
    }

    private DamageFilter ParseDamageFilter(string value)
    {
        bool isPercentage = value.Contains('%');
        string cleanValue = value.Replace("%", "");

        if (!cleanValue.Contains('-'))
        {
            int exact = int.Parse(cleanValue);
            return new DamageFilter(exact, exact, isPercentage);
        }

        var parts = cleanValue.Split('-');
        int? min = int.TryParse(parts[0], out int rMin) ? rMin : null;
        int? max = (parts.Length > 1 && int.TryParse(parts[1], out int rMax)) ? rMax : null;

        return new DamageFilter(min, max, isPercentage);
    }

    public class CitProperties
    {
        public ZipArchiveEntry Entry { get; set; }

        public PropertiesType Type
        {
            get;
            set => field = value switch
            {
                PropertiesType.Item => value,
                _ => throw new NotImplementedException()
            };
        } = PropertiesType.Item;

        public int? Weight { get; set; }

        public List<Item>? Items { get; set; }

        public DamageFilter? Damage { get; set; }

        public Range? StackSize { get; set; }

        public PlayerHand? Hand { get; set; }

        public List<string>? Enchantments { get; set; }

        public Range? EnchantmentLevels { get; set; }

        public Dictionary<string, object>? CitNbts { get; set; }

        public Dictionary<string, object>? CitComponents { get; set; }


        public Dictionary<string, object> Components { get; set; } = [];


        public string? Texture { get; set; }

        public Dictionary<string, string>? LayerTextures { get; set; }

        public string? Model { get; set; }

        public Dictionary<string, string>? ModelStates { get; set; }
    }

    public record DamageFilter(int? Min, int? Max, bool IsPercentage);

    public enum PlayerHand
    {
        Any,
        Main,
        Off
    }

    public enum PropertiesType
    {
        Item,
        Enchantment,
        Armor,
        Elytra
    }

    public record Item(string Namespace, string Id)
    {
        public override string ToString() => $"{Namespace}:{Id}";

        public static Item Parse(string value)
        {
            value = value.ToLower();
            if (value.Contains(" ")) throw new ArgumentException("Invalid item name", nameof(value));

            int index = value.IndexOf(':');
            if (index > -1)
            {
                return new(value[..index], value[(index + 1)..]);
            }

            return new("minecraft", value);
        }
    }
}