using FocusGrid.Models;

namespace FocusGrid.Interfaces;

public interface ITaskManager
{
    int MaxActiveTasks { get; }
    int ActiveTaskCount { get; }
    event Action? TasksChanged;

    OperationResult AddTask(string title, TaskPriority priority, DateTime? deadline);
    OperationResult CompleteTask(Guid id);
    OperationResult RemoveTask(Guid id);
}