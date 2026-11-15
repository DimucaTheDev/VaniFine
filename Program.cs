using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Minecraft;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.ModelTypes.Condition;
using VaniFine.Minecraft.ModelTypes.Select;
using VaniFine.Minecraft.Tint;
using VaniFine.Properties;
using VaniFine.Services;
using VaniFine.Utils;

namespace VaniFine;

public class Program
{
    public static Version AppVersion => typeof(Program).Assembly.GetName().Version!;

    static void Main(string[] args)
    {
        SetupLogger();

        var pack = args.FirstOrDefault();

        if (string.IsNullOrEmpty(pack))
        {
            if (OperatingSystem.IsWindows())
            {
                pack = Win32Api.SelectZipFile();
            }
            else
            {
                Console.Write("Enter path to a resource pack: ");
                pack = Console.ReadLine();
            }
        }

        if (!File.Exists(pack))
        {
            Log.Error("Could not find resource pack at {Path}!", pack ?? "<empty>");
            return;
        }


        try
        {
            var context = new ConvertationContext
            {
                ResourcePackPath = pack
            };

            var httpService = new HttpService();
            var packExtractor = new PackExtractor(context);
            var citParser = new CitParser(context);
            var itemGenerator = new ItemGenerator(context, packExtractor, httpService);
            var converter = new ResourcePackConverter(context, packExtractor, citParser, itemGenerator, httpService);

            converter.ConvertPack();
        }
        catch (Exception e)
        {
            Log.Fatal(e, "Critical error occurred during pack convertation!");
            throw;
        }

        Log.Information("Done");
        Thread.Sleep(5000);
        Log.CloseAndFlush();

        return;
        Console.WriteLine(JsonConvert.SerializeObject(new ItemDefinition()
        {
            Model = new ComponentSelect()
            {
                ComponentId = "minecraft:enchantments",
                Cases =
                [
                    new SelectCaseMatch()
                    {
                        When = new Dictionary<string, int>() { { "minecraft:sharpness", 1 } },
                        ItemModel = new ModelItemModelType()
                        {
                            ModelId = "minecraft:item/tomato"
                        }
                    }
                ],
                Fallback = new ModelItemModelType()
                {
                    ModelId = "minecraft:item/apple"
                }
            }
        }, Formatting.Indented));
    }

    static void SetupLogger()
    {
        string tempFilePath = Path.Combine(Path.GetTempPath(), $"VaniFine_{DateTime.Now:hh-mm_dd-MM-yy}.txt");
        string outputTemplate = "{ElapsedTime} [{Level:u1}] {Message:lj}{NewLine}{Exception}";
        Log.Logger = new LoggerConfiguration()
#if DEBUG
            .MinimumLevel.Debug()
#else
            .MinimumLevel.Information()
            .WriteTo.File(
                path: tempFilePath,
                outputTemplate: outputTemplate,  
                rollingInterval: RollingInterval.Day
            )
#endif
            .Enrich.With(new ElapsedTimeEnricher())
            .WriteTo.Console(
                outputTemplate: outputTemplate,
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code
            )
            .CreateLogger();

        Log.Information("VaniFine {Version}", AppVersion.ToString(2));
        Log.Information("CIT-to-Vanilla resource pack converter.");
        Log.Information("https://github.com/DimucaTheDev/VaniFine");

        string logo = """
                           
                         █████   █████                       ███  ███████████  ███                     
                        ░░███   ░░███                       ░░░  ░░███░░░░░░█ ░░░                      
                         ░███    ░███   ██████   ████████   ████  ░███   █ ░  ████  ████████    ██████ 
                         ░███    ░███  ░░░░░███ ░░███░░███ ░░███  ░███████   ░░███ ░░███░░███  ███░░███
                         ░░███   ███    ███████  ░███ ░███  ░███  ░███░░░█    ░███  ░███ ░███ ░███████ 
                          ░░░█████░    ███░░███  ░███ ░███  ░███  ░███  ░     ░███  ░███ ░███ ░███░░░  
                            ░░███     ░░████████ ████ █████ █████ █████       █████ ████ █████░░██████ 
                             ░░░       ░░░░░░░░ ░░░░ ░░░░░ ░░░░░ ░░░░░       ░░░░░ ░░░░ ░░░░░  ░░░░░░  
                                  
                      """;
        foreach (var line in logo.Split('\n'))
            Log.Information(line);
        Log.Information("Log file: {File}", tempFilePath);
    }
}