namespace VaniFine;

public class ResourcePackConverter
{
    public static void ConvertPack(string path)
    {
        var rpDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft",
            "resourcepacks", $"VF_{Path.GetFileNameWithoutExtension(path)}");
        var context = new ConvertationContext()
        {
            ResourcePackPath = path,
            ResourcePackDirectory = rpDir,
        };
    }
}