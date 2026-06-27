using Newtonsoft.Json;
using VaniFine.Minecraft;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.ModelTypes.Condition;
using VaniFine.Minecraft.ModelTypes.Select;
using VaniFine.Minecraft.Tint;

namespace VaniFine;

public class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine(
            JsonConvert.SerializeObject(new ItemDefinition()
            {
                Model = new ComponentSelect()
                {
                    ComponentId = "minecraft:custom_name",
                    Cases =
                    [
                        new SelectCaseMatch("Lemon", new ModelItemModelType { ModelId = "minecraft:item/lemon" })
                    ],
                    Fallback = new ModelItemModelType()
                    {
                        ModelId = "minecraft:item/apple"
                    }
                }
            }, Formatting.Indented));
        return;
        Console.WriteLine("Hello World!");
        string pack = args.FirstOrDefault(Console.ReadLine());
        ResourcePackConverter.ConvertPack(pack);
    }
}