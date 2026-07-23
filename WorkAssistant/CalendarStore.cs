using System.IO;
using System.Text.Json;

namespace WorkAssistant;

public sealed class CalendarStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public CalendarStore()
    {
        var folder = AppPaths.DataFolder;
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "calendar.json");
    }

    public Dictionary<string, string> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions) ?? [];
        }
        catch (Exception ex)
        {
            App.LogException("Load calendar", ex);
            return [];
        }
    }

    public void Save(Dictionary<string, string> notes)
    {
        var cleaned = notes
            .Where(pair => !string.IsNullOrWhiteSpace(pair.Value))
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        var tempPath = $"{_filePath}.tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(cleaned, JsonOptions));

        try
        {
            if (File.Exists(_filePath))
            {
                File.Replace(tempPath, _filePath, null);
            }
            else
            {
                File.Move(tempPath, _filePath);
            }
        }
        catch
        {
            File.Copy(tempPath, _filePath, overwrite: true);
            File.Delete(tempPath);
        }
    }
}
