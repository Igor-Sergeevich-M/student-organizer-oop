namespace FocusGrid.Models;

public class FocusSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime StartedAt { get; set; } = DateTime.Now;
    public DateTime? EndedAt { get; set; }
    public int PlannedMinutes { get; set; }
    public int ActualMinutes { get; set; }
    public string ModeName { get; set; } = string.Empty;
    public FocusSessionStatus Status { get; set; } = FocusSessionStatus.Interrupted;
}