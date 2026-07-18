using System.IO.Compression;

namespace VaniFine.Extensions;

public static class ZipExtensions
{
    public static string ReadAllText(this ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static ZipArchiveEntry GetEntryOrThrow(this ZipArchive archive, string entryName)
    {
        return archive.GetEntry(entryName) ?? throw new InvalidOperationException($"Entry {entryName} not found");
    }

    public static bool IsFolder(this ZipArchiveEntry entry) => entry.Length == 0 || entry.FullName.EndsWith("/");

    public static bool IsMacFile(this ZipArchiveEntry entry)
    {
        var normalizedPath = entry.FullName.Replace('\\', '/');

        if (normalizedPath.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase))
            return true;

        var fileName = Path.GetFileName(normalizedPath);

        if (fileName.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase) || fileName.StartsWith("._"))
            return true;


        return false;
    }
}