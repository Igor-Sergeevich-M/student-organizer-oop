using FocusGrid.Interfaces;
using FocusGrid.Models;

namespace FocusGrid.Services;

public class StatisticsService : IStatisticsTracker
{
    private const int MaxHistory = 200;

    private readonly AppData _data;
    private readonly IStorageService _storage;

    public event Action? Changed;

    public StatisticsService(AppData data, IStorageService storage)
    {
        _data = data;
        _storage = storage;
    }

    public UserStatistics Statistics
    {
        get
        {
            EnsureToday();
            return _data.Statistics;
        }
    }

    public double TaskGoalProgress =>
        Math.Min(1.0, (double)Statistics.CompletedTasksToday / Math.Max(1, Statistics.DailyTaskGoal));

    public double FocusGoalProgress =>
        Math.Min(1.0, (double)Statistics.FocusMinutesToday / Math.Max(1, Statistics.DailyFocusMinutesGoal));

    public void RegisterTaskCompleted()
    {
        var s = Statistics;
        s.CompletedTasksToday++;
        s.TotalCompletedTasks++;
        Persist();
    }

    // Минуты фокуса засчитываются только за завершённые сессии.
    // Прерванные попадают в историю, но минуты не добавляют.
    public void RegisterSession(FocusSession session)
    {
        var s = Statistics;
        s.SessionHistory.Add(session);
        if (s.SessionHistory.Count > MaxHistory)
            s.SessionHistory.RemoveRange(0, s.SessionHistory.Count - MaxHistory);

        if (session.Status == FocusSessionStatus.Completed)
        {
            s.FocusMinutesToday += session.ActualMinutes;
            s.TotalFocusMinutes += session.ActualMinutes;
        }
        Persist();
    }

    public IReadOnlyList<FocusSession> GetRecentSessions(int count) =>
        _data.Statistics.SessionHistory.OrderByDescending(x => x.StartedAt).Take(count).ToList();

    private void EnsureToday()
    {
        var s = _data.Statistics;
        if (s.TodayDate.Date != DateTime.Today)
        {
            s.TodayDate = DateTime.Today;
            s.CompletedTasksToday = 0;
            s.FocusMinutesToday = 0;
        }
    }

    private void Persist()
    {
        _storage.Save(_data);
        Changed?.Invoke();
    }
}