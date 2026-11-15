using VaniFine.Minecraft.Tint;
using VaniFine.Minecraft.Tint.Sources;

namespace VaniFine.Utils;

public static class TintSourceRegistry
{
    public static IReadOnlyDictionary<string, Type> Types { get; }

    static TintSourceRegistry()
    {
        Dictionary<string, Type> types = [];
        foreach (var type in typeof(TintSourceRegistry).Assembly.GetTypes()
                     .Where(t => typeof(TintSource).IsAssignableFrom(t) && !t.IsAbstract))
        {
            TintSource source = (TintSource)Activator.CreateInstance(type)!;
            types[source.Type] = type;
        }

        Types = types;
    }
}