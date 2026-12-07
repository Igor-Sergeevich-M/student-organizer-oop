using System.Windows.Media;
using FocusGrid.Models;

namespace FocusGrid.UI;

public class SessionRow
{
    private static readonly Brush Acid = (Brush)new BrushConverter().ConvertFromString("#C6FF00")!;
    private static readonly Brush Magenta = (Brush)new BrushConverter().ConvertFromString("#FF2BD6")!;

    public string Text { get; }
    public Brush Brush { get; }

    public SessionRow(FocusSession s)
    {
        if (s.Status == FocusSessionStatus.Completed)
        {
            Text = $"✔ {s.StartedAt:dd.MM HH:mm} · {s.ModeName} · {s.PlannedMinutes} мин";
            Brush = Acid;
        }
        else
        {
            Text = $"✖ {s.StartedAt:dd.MM HH:mm} · {s.ModeName} · {s.ActualMinutes}/{s.PlannedMinutes} мин";
            Brush = Magenta;
        }
    }
}