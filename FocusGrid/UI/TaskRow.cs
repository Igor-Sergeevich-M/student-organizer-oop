using System.Windows.Media;
using FocusGrid.Models;

namespace FocusGrid.UI;

public class TaskRow
{
    private static readonly Brush Magenta = Hex("#FF2BD6");
    private static readonly Brush Yellow = Hex("#FFD400");
    private static readonly Brush Cyan = Hex("#00F0FF");
    private static readonly Brush Muted = Hex("#8A8AA0");

    public Guid Id { get; }
    public string Title { get; }
    public string PriorityText { get; }
    public Brush PriorityBrush { get; }
    public string DeadlineText { get; }
    public Brush DeadlineBrush { get; }

    public TaskRow(TaskItem task)
    {
        Id = task.Id;
        Title = task.Title;
        PriorityText = PriorityName(task.Priority);
        PriorityBrush = PriorityBrushFor(task.Priority);

        if (task.Deadline is null)
        {
            DeadlineText = "без дедлайна";
            DeadlineBrush = Muted;
        }
        else if (task.Deadline.Value.Date < DateTime.Today)
        {
            DeadlineText = $"⚠ просрочено: {task.Deadline:dd.MM.yyyy}";
            DeadlineBrush = Magenta;
        }
        else if (task.Deadline.Value.Date == DateTime.Today)
        {
            DeadlineText = "⏰ дедлайн сегодня";
            DeadlineBrush = Yellow;
        }
        else
        {
            DeadlineText = $"до {task.Deadline:dd.MM.yyyy}";
            DeadlineBrush = Muted;
        }
    }

    public static string PriorityName(TaskPriority p) => p switch
    {
        TaskPriority.Low => "НИЗКИЙ",
        TaskPriority.Medium => "СРЕДНИЙ",
        _ => "ВЫСОКИЙ"
    };

    public static Brush PriorityBrushFor(TaskPriority p) => p switch
    {
        TaskPriority.Low => Cyan,
        TaskPriority.Medium => Yellow,
        _ => Magenta
    };

    private static Brush Hex(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
}