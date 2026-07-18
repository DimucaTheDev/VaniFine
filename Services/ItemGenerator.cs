using Serilog;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.ModelTypes.Condition;
using VaniFine.Minecraft.ModelTypes.RangeDispatch;
using VaniFine.Minecraft.ModelTypes.Select;

namespace VaniFine.Services;

public class ItemGenerator(ConvertationContext context)
{
    private ConvertationContext _context = context;

    public void BuildAll()
    {
        foreach (var item in _context.ItemConfigs)
        {
            BuildItem(item.Key, item.Value);
        }
    }

    private void BuildItem(string itemId, List<CitParser.CitProperties> cit)
    {
        var item = CitParser.Item.Parse(itemId);

        ItemModelType currentRoot = new ModelItemModelType() { ModelId = $"{item.Namespace}:item/{item.Id}" };
        var orderedConfigs =
            cit.OrderBy(c => c.Entry.Name)
                .ThenBy(c => c.Weight ?? 0)
                .Select(PreprocessComponents)
                .ToList();

        

        Log.Information("Generated item {Item}", item);
    }

    private CitParser.CitProperties PreprocessComponents(CitParser.CitProperties cit)
    {
        if ((cit.CitNbts?.Any() ?? false) && (cit.CitComponents?.Any() ?? false))
        {
            Log.Warning("Config {Path} contains both NBT and Component conditionals. NBTs will be ignored",
                cit.Entry.FullName);
            cit.CitNbts =
                []; //todo: maybe ignore nbts that conflict with existing comp. values, but otherwise port them? 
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
                cit.CitComponents.Add(component, value);
            }

            cit.CitNbts = [];
        }


        if (cit.CitComponents?.Count > 0)
        {
            foreach (var (component, value) in cit.CitComponents)
            {
                switch (component, cit.Items!.First().ToString())
                {
                    case ("minecraft:entity_data.variant", "minecraft:painting"):
                        cit.Components["minecraft:painting/variant"] = value;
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