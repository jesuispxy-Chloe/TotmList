using System.Windows;

namespace WorkAssistant;

public partial class TaskEditorWindow : Window
{
    private readonly TaskItem _task;

    public TaskEditorWindow(TaskItem task, bool isNewTask)
    {
        InitializeComponent();
        _task = task;
        DataContext = _task;
        HeadingText.Text = isNewTask ? "New Task" : "Edit Task";
        Title = $"TotmList - {HeadingText.Text}";
        Loaded += (_, _) => TitleBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_task.Title))
        {
            MessageBox.Show(this, "Title is required.", "Task", MessageBoxButton.OK, MessageBoxImage.Information);
            TitleBox.Focus();
            return;
        }

        _task.Title = _task.Title.Trim();
        _task.Source = _task.Source.Trim();
        _task.OneNoteLink = _task.OneNoteLink.Trim();
        _task.Progress = string.IsNullOrWhiteSpace(_task.Progress) ? "Not Started" : _task.Progress.Trim();
        _task.Priority = _task.Priority.Trim();
        _task.DueDate = _task.DueDate.Trim();

        DialogResult = true;
    }
}
