using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace WorkAssistant;

public sealed class TaskItem : INotifyPropertyChanged
{
    private string _title = "";
    private string _source = "";
    private string _oneNoteLink = "";
    private string _progress = "Not Started";
    private string _priority = "";
    private string _dueDate = "";
    private bool _isCompleted;
    private bool _isExpanded;
    private DateTime _lastUpdated = DateTime.Now;

    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set => SetField(ref _title, value ?? "");
    }

    public string Source
    {
        get => _source;
        set => SetField(ref _source, value ?? "");
    }

    public string OneNoteLink
    {
        get => _oneNoteLink;
        set => SetField(ref _oneNoteLink, value ?? "");
    }

    public string Progress
    {
        get => _progress;
        set => SetField(ref _progress, value ?? "Not Started");
    }

    public string Priority
    {
        get => _priority;
        set => SetField(ref _priority, value ?? "");
    }

    public string DueDate
    {
        get => _dueDate;
        set => SetField(ref _dueDate, value ?? "");
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            if (SetField(ref _isCompleted, value) && value && !Progress.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                Progress = "Completed";
            }
        }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetField(ref _isExpanded, value, touch: false);
    }

    public DateTime CreatedTime { get; set; } = DateTime.Now;

    public DateTime LastUpdated
    {
        get => _lastUpdated;
        set => SetField(ref _lastUpdated, value, touch: false);
    }

    [JsonIgnore]
    public bool HasOneNoteLink => !string.IsNullOrWhiteSpace(OneNoteLink);

    [JsonIgnore]
    public string SummaryLine
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Progress))
            {
                return Progress;
            }

            return string.IsNullOrWhiteSpace(Source) ? "No progress set" : Source;
        }
    }

    [JsonIgnore]
    public string CreatedDisplay => CreatedTime.ToString("yyyy-MM-dd HH:mm");

    [JsonIgnore]
    public string UpdatedDisplay => LastUpdated.ToString("yyyy-MM-dd HH:mm");

    public bool Matches(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return Contains(Title, query)
            || Contains(Source, query)
            || Contains(Progress, query)
            || Contains(OneNoteLink, query)
            || Contains(Priority, query)
            || Contains(DueDate, query);
    }

    public TaskItem Clone()
    {
        return new TaskItem
        {
            Id = Id,
            Title = Title,
            Source = Source,
            OneNoteLink = OneNoteLink,
            Progress = Progress,
            Priority = Priority,
            DueDate = DueDate,
            IsCompleted = IsCompleted,
            IsExpanded = IsExpanded,
            CreatedTime = CreatedTime,
            LastUpdated = LastUpdated
        };
    }

    public void CopyEditableFieldsFrom(TaskItem other)
    {
        Title = other.Title;
        Source = other.Source;
        OneNoteLink = other.OneNoteLink;
        Progress = other.Progress;
        Priority = other.Priority;
        DueDate = other.DueDate;
    }

    public void Normalize()
    {
        _title ??= "";
        _source ??= "";
        _oneNoteLink ??= "";
        _progress = string.IsNullOrWhiteSpace(_progress) ? "Not Started" : _progress;
        _priority ??= "";
        _dueDate ??= "";

        if (Id == Guid.Empty)
        {
            Id = Guid.NewGuid();
        }

        if (CreatedTime == default)
        {
            CreatedTime = DateTime.Now;
        }

        if (LastUpdated == default)
        {
            LastUpdated = CreatedTime;
        }
    }

    private static bool Contains(string value, string query)
    {
        return value?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private bool SetField<T>(ref T field, T value, bool touch = true, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;

        if (touch && propertyName != nameof(LastUpdated))
        {
            _lastUpdated = DateTime.Now;
            OnPropertyChanged(nameof(LastUpdated));
            OnPropertyChanged(nameof(UpdatedDisplay));
        }

        OnPropertyChanged(propertyName);

        if (propertyName is nameof(OneNoteLink))
        {
            OnPropertyChanged(nameof(HasOneNoteLink));
        }

        if (propertyName is nameof(Progress) or nameof(Source))
        {
            OnPropertyChanged(nameof(SummaryLine));
        }

        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
