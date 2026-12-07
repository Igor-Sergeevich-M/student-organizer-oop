namespace FocusGrid.Models;

public class UserStatistics
{
    public DateTime TodayDate { get; set; }
    public int CompletedTasksToday { get; set; }
    public int TotalCompletedTasks { get; set; }
    public int FocusMinutesToday { get; set; }
    public int TotalFocusMinutes { get; set; }

    public int DailyTaskGoal { get; set; } = 3;
    public int DailyFocusMinutesGoal { get; set; } = 60;

    public List<FocusSession> SessionHistory { get; set; } = new();
}