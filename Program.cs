using Newtonsoft.Json;
using Serilog;
using VaniFine.Minecraft;
using VaniFine.Minecraft.ModelTypes;
using VaniFine.Minecraft.ModelTypes.Condition;
using VaniFine.Minecraft.ModelTypes.Select;
using VaniFine.Minecraft.Tint;
using VaniFine.Services;

namespace VaniFine;

public class Program
{
    static Version AppVersion => typeof(Program).Assembly.GetName().Version!;

    static void Main(string[] args)
    {
        SetupLogger();

        var pack =
            @"C:\Users\DimucaTheDev\Downloads\What Painting I'm Looking At.zip"; //args.FirstOrDefault(Console.ReadLine())!;

        try
        {
            var context = new ConvertationContext
            {
                ResourcePackPath = pack
            };
            var converter = new ResourcePackConverter(context, new(context), new CitParser(context), new(context));

            converter.ConvertPack();
        }
        catch (Exception e)
        {
            Log.Error(e, "Critical error occurred during pack convertation!");
            throw;
        }

        Log.Information("Done");
        Thread.Sleep(5000);
        Log.CloseAndFlush();

        Console.WriteLine(JsonConvert.SerializeObject(new ComponentSelect()
        {
            ComponentId = "minecraft:custom_name",
            Cases =
            [
                new SelectCaseMatch("Tomato", new ModelItemModelType()
                {
                    ModelId = "minecraft:item/tomato"
                })
            ],
            Fallback = new ModelItemModelType()
            {
                ModelId = "minecraft:item/apple"
            }
        }));
    }

    static void SetupLogger()
    {
        string tempFilePath = Path.Combine(Path.GetTempPath(), $"VaniFine_{DateTime.Now:hh-mm_dd-MM-yy}.txt");
        string outputTemplate = "{ElapsedTime} [{Level:u1}] {Message:lj}{NewLine}{Exception}";

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .Enrich.With(new ElapsedTimeEnricher())
            .WriteTo.Console(
                outputTemplate: outputTemplate,
                theme: Serilog.Sinks.SystemConsole.Themes.AnsiConsoleTheme.Code
            )
#if RELEASE
            .WriteTo.File(
                path: tempFilePath,
                outputTemplate: outputTemplate,  
                rollingInterval: RollingInterval.Day
            )
#endif
            .CreateLogger();

        Log.Information("VaniFine({Version})    CIT-to-Vanilla convert tool. https://github.com/DimucaTheDev/VaniFine",
            AppVersion.ToString(2));

        Log.Information("Logging to {File}", tempFilePath);
    }
}