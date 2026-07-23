using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace WorkAssistant;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly TaskStore _store = new();
    private readonly CalendarStore _calendarStore = new();
    private readonly List<TaskItem> _allTasks = [];
    private readonly Dictionary<string, string> _calendarNotes;
    private readonly List<DateTime> _monthOptions = [];
    private string _searchText = "";
    private bool _isRefreshing;
    private bool _isCompletedSectionExpanded = true;
    private bool _isRenderingCalendar;
    private UniformGrid? _calendarGrid;
    private ComboBox? _monthSelector;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<TaskItem> ActiveTasks { get; } = [];

    public ObservableCollection<TaskItem> CompletedTasks { get; } = [];

    public bool IsCompletedSectionExpanded
    {
        get => _isCompletedSectionExpanded;
        set
        {
            if (_isCompletedSectionExpanded == value)
            {
                return;
            }

            _isCompletedSectionExpanded = value;
            OnPropertyChanged(nameof(IsCompletedSectionExpanded));
        }
    }

    public string ActiveCountText => $"{ActiveTasks.Count} active";

    public string CompletedHeaderText => $"Completed ({CompletedTasks.Count})";

    public bool HasNoActiveTasks => ActiveTasks.Count == 0;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        _calendarNotes = _calendarStore.Load();

        foreach (var task in _store.Load())
        {
            RegisterTask(task);
            _allTasks.Add(task);
        }

        RefreshVisibleTasks();
        BuildTabbedShell();
    }

    public void RunNewTaskSmokeTest()
    {
        var task = new TaskItem
        {
            Title = "Smoke test",
            Progress = "Not Started",
            IsExpanded = true,
            CreatedTime = DateTime.Now,
            LastUpdated = DateTime.Now
        };

        var editor = new TaskEditorWindow(task, isNewTask: true) { Owner = this };
        editor.Show();
        editor.Close();
    }

    private void RegisterTask(TaskItem task)
    {
        task.PropertyChanged -= Task_PropertyChanged;
        task.PropertyChanged += Task_PropertyChanged;
    }

    private void Task_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isRefreshing)
        {
            return;
        }

        SaveNow();

        if (e.PropertyName == nameof(TaskItem.IsCompleted) || ShouldRefreshForSearch(e.PropertyName))
        {
            RefreshVisibleTasks();
        }
    }

    private bool ShouldRefreshForSearch(string? propertyName)
    {
        if (string.IsNullOrWhiteSpace(_searchText))
        {
            return false;
        }

        return propertyName is nameof(TaskItem.Title)
            or nameof(TaskItem.Source)
            or nameof(TaskItem.Progress)
            or nameof(TaskItem.OneNoteLink)
            or nameof(TaskItem.Priority)
            or nameof(TaskItem.DueDate);
    }

    private void NewTask_Click(object sender, RoutedEventArgs e)
    {
        var now = DateTime.Now;
        var task = new TaskItem
        {
            CreatedTime = now,
            LastUpdated = now,
            Progress = "Not Started",
            IsExpanded = true
        };

        var editor = new TaskEditorWindow(task, isNewTask: true) { Owner = this };
        if (editor.ShowDialog() != true)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(task.Title))
        {
            MessageBox.Show(this, "Title is required.", "New Task", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        RegisterTask(task);
        _allTasks.Insert(0, task);
        SaveNow();
        RefreshVisibleTasks();
    }

    private void EditTask_Click(object sender, RoutedEventArgs e)
    {
        if (ResolveTask(sender) is not { } task)
        {
            return;
        }

        OpenEditor(task);
    }

    private void DeleteTask_Click(object sender, RoutedEventArgs e)
    {
        if (ResolveTask(sender) is not { } task)
        {
            return;
        }

        var result = MessageBox.Show(
            this,
            $"Delete \"{task.Title}\"?",
            "Delete Task",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        task.PropertyChanged -= Task_PropertyChanged;
        _allTasks.Remove(task);
        SaveNow();
        RefreshVisibleTasks();
    }

    private void ToggleTask_Click(object sender, RoutedEventArgs e)
    {
        if (ResolveTask(sender) is { } task)
        {
            task.IsExpanded = !task.IsExpanded;
            SaveNow();
        }
    }

    private void TaskTitle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (ResolveTask(sender) is { } task)
        {
            task.IsExpanded = !task.IsExpanded;
            SaveNow();
        }
    }

    private void TaskTitleBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (ResolveTask(sender) is { Title: var title } task && string.IsNullOrWhiteSpace(title))
        {
            task.Title = "Untitled task";
            SaveNow();
        }
    }

    private void TaskCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && ResolveTask(sender) is { } task)
        {
            OpenEditor(task);
        }
    }

    private void OpenEditor(TaskItem task)
    {
        var draft = task.Clone();
        var editor = new TaskEditorWindow(draft, isNewTask: false) { Owner = this };

        if (editor.ShowDialog() != true)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(draft.Title))
        {
            MessageBox.Show(this, "Title is required.", "Edit Task", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        task.CopyEditableFieldsFrom(draft);
        task.LastUpdated = DateTime.Now;
        SaveNow();
        RefreshVisibleTasks();
    }

    private void OpenOneNote_Click(object sender, RoutedEventArgs e)
    {
        if (ResolveTask(sender) is not { } task || string.IsNullOrWhiteSpace(task.OneNoteLink))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(task.OneNoteLink) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open link.\n\n{ex.Message}", "Open Link", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExpandAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var task in _allTasks)
        {
            task.IsExpanded = true;
        }

        SaveNow();
    }

    private void CollapseAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var task in _allTasks)
        {
            task.IsExpanded = false;
        }

        SaveNow();
    }

    private void ToggleCompletedSection_Click(object sender, RoutedEventArgs e)
    {
        IsCompletedSectionExpanded = !IsCompletedSectionExpanded;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchText = SearchBox.Text.Trim();
        RefreshVisibleTasks();
    }

    private void AlwaysOnTop_Changed(object sender, RoutedEventArgs e)
    {
        Topmost = AlwaysOnTopToggle.IsChecked == true;
    }

    private void BuildTabbedShell()
    {
        if (Content is not UIElement taskPage)
        {
            return;
        }

        Content = null;

        var tabs = new TabControl
        {
            Margin = new Thickness(12),
            Background = Brush("#EFE3BC"),
            BorderThickness = new Thickness(0),
            FontWeight = FontWeights.Bold
        };

        tabs.Items.Add(new TabItem
        {
            Header = "✓ Todo",
            Content = taskPage,
            Padding = new Thickness(14, 8, 14, 8),
            Foreground = Brush("#2A1711")
        });

        tabs.Items.Add(new TabItem
        {
            Header = "▦ Calendar",
            Content = BuildCalendarPage(),
            Padding = new Thickness(14, 8, 14, 8),
            Foreground = Brush("#2A1711")
        });

        Content = tabs;
    }

    private UIElement BuildCalendarPage()
    {
        var page = new DockPanel
        {
            Margin = new Thickness(14),
            LastChildFill = true
        };

        var header = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 14)
        };

        var title = new TextBlock
        {
            Text = "Calendar",
            FontSize = 30,
            FontWeight = FontWeights.Bold,
            Foreground = Brush("#2A1711"),
            VerticalAlignment = VerticalAlignment.Center
        };

        DockPanel.SetDock(title, Dock.Left);
        header.Children.Add(title);

        _monthSelector = new ComboBox
        {
            Width = 210,
            MinHeight = 38,
            Background = Brush("#FBF1CF"),
            Foreground = Brush("#2A1711"),
            BorderBrush = Brush("#2A1711"),
            BorderThickness = new Thickness(2),
            FontWeight = FontWeights.Bold,
            Padding = new Thickness(8, 5, 8, 5),
            HorizontalAlignment = HorizontalAlignment.Right
        };

        PopulateMonthSelector();
        _monthSelector.SelectionChanged += (_, _) => RenderCalendar();
        DockPanel.SetDock(_monthSelector, Dock.Right);
        header.Children.Add(_monthSelector);

        DockPanel.SetDock(header, Dock.Top);
        page.Children.Add(header);

        var frame = new Border
        {
            Background = Brush("#E8C77D"),
            BorderBrush = Brush("#2A1711"),
            BorderThickness = new Thickness(3),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10)
        };

        _calendarGrid = new UniformGrid
        {
            Columns = 7,
            Rows = 7
        };

        frame.Child = _calendarGrid;
        page.Children.Add(frame);
        RenderCalendar();

        return page;
    }

    private void PopulateMonthSelector()
    {
        if (_monthSelector is null)
        {
            return;
        }

        _monthOptions.Clear();
        _monthSelector.Items.Clear();

        var start = new DateTime(DateTime.Today.Year, 1, 1);
        for (var i = 0; i < 18; i++)
        {
            var month = start.AddMonths(i);
            _monthOptions.Add(month);
            _monthSelector.Items.Add(month.ToString("MMMM yyyy", CultureInfo.CurrentCulture));
        }

        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var selectedIndex = _monthOptions.FindIndex(month => month.Year == currentMonth.Year && month.Month == currentMonth.Month);
        _monthSelector.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
    }

    private void RenderCalendar()
    {
        if (_calendarGrid is null || _monthSelector is null || _monthSelector.SelectedIndex < 0 || _monthSelector.SelectedIndex >= _monthOptions.Count)
        {
            return;
        }

        _isRenderingCalendar = true;
        try
        {
            _calendarGrid.Children.Clear();

            var headers = new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" };
            for (var i = 0; i < headers.Length; i++)
            {
                _calendarGrid.Children.Add(BuildCalendarHeader(headers[i], i >= 5));
            }

            var month = _monthOptions[_monthSelector.SelectedIndex];
            var first = new DateTime(month.Year, month.Month, 1);
            var daysInMonth = DateTime.DaysInMonth(month.Year, month.Month);
            var startOffset = ((int)first.DayOfWeek + 6) % 7;

            for (var cell = 0; cell < 42; cell++)
            {
                var day = cell - startOffset + 1;
                if (day < 1 || day > daysInMonth)
                {
                    _calendarGrid.Children.Add(BuildBlankCalendarCell());
                    continue;
                }

                var date = new DateTime(month.Year, month.Month, day);
                _calendarGrid.Children.Add(BuildDayCell(date));
            }
        }
        finally
        {
            _isRenderingCalendar = false;
        }
    }

    private UIElement BuildCalendarHeader(string text, bool isWeekend)
    {
        return new Border
        {
            Background = isWeekend ? Brush("#F4C1DA") : Brush("#F6E6B9"),
            BorderBrush = Brush("#2A1711"),
            BorderThickness = new Thickness(1.5),
            Padding = new Thickness(6, 3, 6, 3),
            Child = new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.Bold,
                Foreground = isWeekend ? Brush("#D000B8") : Brush("#2A1711")
            }
        };
    }

    private UIElement BuildBlankCalendarCell()
    {
        return new Border
        {
            Background = Brush("#EBD8A5"),
            BorderBrush = Brush("#7C6443"),
            BorderThickness = new Thickness(0.8),
            MinHeight = 86
        };
    }

    private UIElement BuildDayCell(DateTime date)
    {
        var isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var key = DateKey(date);
        _calendarNotes.TryGetValue(key, out var note);

        var cell = new Border
        {
            Background = isWeekend ? Brush("#F3D3C8") : Brush("#F8E8BD"),
            BorderBrush = Brush("#2A1711"),
            BorderThickness = new Thickness(1.2),
            Padding = new Thickness(4),
            MinHeight = 86
        };

        var layout = new DockPanel
        {
            LastChildFill = true
        };

        var top = new DockPanel
        {
            Margin = new Thickness(0, 0, 0, 3)
        };

        top.Children.Add(new TextBlock
        {
            Text = date.Day.ToString(CultureInfo.InvariantCulture),
            Foreground = Brush("#1C62B8"),
            FontWeight = FontWeights.Bold,
            FontSize = 13,
            TextDecorations = TextDecorations.Underline
        });

        if (isWeekend)
        {
            var weekendTag = new TextBlock
            {
                Text = date.DayOfWeek == DayOfWeek.Saturday ? "Sat" : "Sun",
                Foreground = Brush("#D000B8"),
                Background = Brush("#CFF7F3"),
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                Padding = new Thickness(5, 0, 5, 0),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(weekendTag, Dock.Right);
            top.Children.Add(weekendTag);
        }

        DockPanel.SetDock(top, Dock.Top);
        layout.Children.Add(top);

        var editor = new TextBox
        {
            Text = note ?? "",
            Tag = key,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Foreground = isWeekend ? Brush("#D000B8") : Brush("#0F0B07"),
            FontWeight = FontWeights.SemiBold,
            FontSize = 13,
            Padding = new Thickness(1),
            ToolTip = date.ToString("yyyy-MM-dd")
        };

        editor.TextChanged += CalendarNote_TextChanged;
        layout.Children.Add(editor);
        cell.Child = layout;

        return cell;
    }

    private void CalendarNote_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isRenderingCalendar || sender is not TextBox { Tag: string key } textBox)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(textBox.Text))
        {
            _calendarNotes.Remove(key);
        }
        else
        {
            _calendarNotes[key] = textBox.Text;
        }

        _calendarStore.Save(_calendarNotes);
    }

    private static string DateKey(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static SolidColorBrush Brush(string color)
    {
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    private TaskItem? ResolveTask(object sender)
    {
        return sender switch
        {
            MenuItem { DataContext: TaskItem task } => task,
            FrameworkElement { DataContext: TaskItem task } => task,
            _ => null
        };
    }

    private void RefreshVisibleTasks()
    {
        _isRefreshing = true;
        try
        {
            ActiveTasks.Clear();
            CompletedTasks.Clear();

            var visibleTasks = _allTasks
                .Where(task => task.Matches(_searchText))
                .OrderByDescending(task => task.LastUpdated)
                .ToList();

            foreach (var task in visibleTasks.Where(task => !task.IsCompleted))
            {
                ActiveTasks.Add(task);
            }

            foreach (var task in visibleTasks.Where(task => task.IsCompleted))
            {
                CompletedTasks.Add(task);
            }
        }
        finally
        {
            _isRefreshing = false;
        }

        OnPropertyChanged(nameof(ActiveCountText));
        OnPropertyChanged(nameof(CompletedHeaderText));
        OnPropertyChanged(nameof(HasNoActiveTasks));
    }

    private void SaveNow()
    {
        try
        {
            _store.Save(_allTasks);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Auto-save failed.\n\n{ex.Message}", "TotmList", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
