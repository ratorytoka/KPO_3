using System.IO.Compression;

namespace Build.Analysis;

internal sealed record CheckResult(bool Success, string Detail);

internal static class BuildCheck
{
    private static readonly HashSet<string> SourceExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".py", ".java", ".kt", ".c", ".cpp", ".js", ".ts", ".go", ".rs"
    };

    public static CheckResult Run(string fileName, byte[] file)
    {
        if (file.Length == 0)
            return new(false, "Загружен пустой файл.");

        string extension = Path.GetExtension(fileName);
        if (!extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            return SourceExtensions.Contains(extension)
                ? new(true, $"Найден непустой исходник {extension}.")
                : new(false, "Загрузите ZIP или исходник с поддерживаемым расширением.");
        }

        try
        {
            using MemoryStream stream = new(file);
            using ZipArchive archive = new(stream, ZipArchiveMode.Read);
            // для зелёного рез-та достаточно одного исходника в zip
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.Length == 0 || !SourceExtensions.Contains(Path.GetExtension(entry.Name)))
                    continue;

                using Stream source = entry.Open();
                if (source.ReadByte() != -1)
                    return new(true, $"В ZIP найден непустой исходник: {entry.FullName}.");
            }

            return new(false, "В ZIP нет непустых исходников с поддерживаемым расширением.");
        }
        catch (InvalidDataException)
        {
            return new(false, "ZIP повреждён или использует неподдерживаемый метод сжатия.");
        }
    }
}
