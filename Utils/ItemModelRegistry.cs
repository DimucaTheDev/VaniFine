using VaniFine.Minecraft.ModelTypes;

namespace VaniFine.Utils;

public static class ItemModelRegistry
{
    public static IReadOnlyDictionary<(string Type, string? Property), Type> Models { get; }

    static ItemModelRegistry()
    {
        Dictionary<(string Type, string? Property), Type> models = new();

        var assembly = typeof(ItemModelType).Assembly;

        foreach (Type type in assembly.GetTypes())
        {
            if (type.IsAbstract)
                continue;

            if (!typeof(ItemModelType).IsAssignableFrom(type))
                continue;

            ItemModelType instance;

            try
            {
                instance = (ItemModelType)Activator.CreateInstance(type)!;
            }
            catch
            {
                continue;
            }

            string modelType = instance.Type;

            string? property = type
                .GetProperty(nameof(SelectItemModelType.Property))
                ?.GetValue(instance)
                ?.ToString();

            var key = (modelType, property);

            if (!models.TryAdd(key, type))
            {
                throw new InvalidOperationException($"Duplicate item model registration: {key}");
            }
        }

        Models = models;
    }
}