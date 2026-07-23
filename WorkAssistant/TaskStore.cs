using System.IO;
using System.Text.Json;

namespace WorkAssistant;

public sealed class TaskStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public TaskStore()
    {
        var folder = AppPaths.DataFolder;
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "tasks.json");
    }

    public IReadOnlyList<TaskItem> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var tasks = JsonSerializer.Deserialize<List<TaskItem>>(json, JsonOptions) ?? [];

            foreach (var task in tasks)
            {
                task.Normalize();
            }

            return tasks;
        }
        catch (Exception ex)
        {
            App.LogException("Load tasks", ex);
            TryBackupBrokenFile();
            return [];
        }
    }

    public void Save(IEnumerable<TaskItem> tasks)
    {
        var tempPath = $"{_filePath}.tmp";
        var taskList = tasks.ToList();

        foreach (var task in taskList)
        {
            task.Normalize();
        }

        var json = JsonSerializer.Serialize(taskList, JsonOptions);
        File.WriteAllText(tempPath, json);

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

    private void TryBackupBrokenFile()
    {
        try
        {
            var backup = $"{_filePath}.broken-{DateTime.Now:yyyyMMddHHmmss}";
            File.Copy(_filePath, backup, overwrite: true);
        }
        catch (Exception ex)
        {
            App.LogException("Backup broken task file", ex);
        }
    }
}
