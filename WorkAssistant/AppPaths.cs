using System.IO;

namespace WorkAssistant;

public static class AppPaths
{
    public static string DataFolder { get; } = ResolveDataFolder();

    public static string ErrorLogPath => Path.Combine(DataFolder, "error.log");

    private static string ResolveDataFolder()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var preferred = Path.Combine(localAppData, "AI Desktop Work Assistant");

        if (TryUseFolder(preferred))
        {
            return preferred;
        }

        var appLocal = Path.Combine(AppContext.BaseDirectory, "Data");
        if (TryUseFolder(appLocal))
        {
            return appLocal;
        }

        var temp = Path.Combine(Path.GetTempPath(), "AI Desktop Work Assistant");
        Directory.CreateDirectory(temp);
        return temp;
    }

    private static bool TryUseFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var probe = Path.Combine(folder, ".write-test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
