using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Serilog;
using VaniFine.Services;

namespace VaniFine;

public class ResourcePackConverter(ConvertationContext context, PackExtractor extractor, CitParser parser, ItemGenerator generator)
{
    private PackExtractor _extractor = extractor;
    private ConvertationContext _context = context;
    private CitParser _parser = parser;
    private ItemGenerator _generator = generator;
    
    public void ConvertPack()
    {
        Log.Information("Selected pack: {Path}", _context.ResourcePackPath);

        if (!_extractor.ValidatePack())
            throw new("Specified zip is not a resource pack! Are you sure its valid?");


        var rpDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft",
            "resourcepacks", $"VF_{Path.GetFileNameWithoutExtension(_context.ResourcePackPath)}");
        _context.ResourcePackDirectory = rpDir;


        Directory.CreateDirectory(rpDir);
        Log.Information("Created directory: {Path}", rpDir);
        
        // #1 create meta and extract icon
        _extractor.RegenerateMeta();
        _extractor.ExtractIcon();
        
        // #2 find
        _extractor.FindCitConfigs();
        
        // #3 parse
        _parser.ParseAllProperties();
        _parser.GroupItems();
        
        // #4 build
        _generator.BuildAll();
    }
}