using System.IO;

namespace MyEventos.Infrastructure;

public static class DatabasePath
{
    private const string FileName = "my_eventos.db";
    private const string FolderName = "MyEventos";

    public static string EnsureAndGetPath()
    {
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            FolderName,
            "data");

        if (!Directory.Exists(baseDir))
        {
            Directory.CreateDirectory(baseDir);
        }

        var dbPath = Path.Combine(baseDir, FileName);
        if (!File.Exists(dbPath))
        {
            using var _ = File.Create(dbPath);
        }

        return dbPath;
    }
}
