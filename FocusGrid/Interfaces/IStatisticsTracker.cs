using FocusGrid.Models;

namespace FocusGrid.Interfaces;

public interface IStatisticsTracker
{
    UserStatistics Statistics { get; }
    double TaskGoalProgress { get; }
    double FocusGoalProgress { get; }
    event Action? Changed;

    void RegisterTaskCompleted();
    void RegisterSession(FocusSession session);
    IReadOnlyList<FocusSession> GetRecentSessions(int count);
}