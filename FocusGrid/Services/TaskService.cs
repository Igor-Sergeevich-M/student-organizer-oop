using FocusGrid.Interfaces;
using FocusGrid.Models;

namespace FocusGrid.Services;

public class TaskService : ITaskManager, ITaskRepository
{
    private const int MaxActive = 5;
    private const int MaxTitleLength = 80;
    private const int KeepCompleted = 30;

    private readonly AppData _data;
    private readonly IStorageService _storage;
    private readonly IStatisticsTracker _statistics;

    public event Action? TasksChanged;

    public TaskService(AppData data, IStorageService storage, IStatisticsTracker statistics)
    {
        _data = data;
        _storage = storage;
        _statistics = statistics;
    }

    public int MaxActiveTasks => MaxActive;
    public int ActiveTaskCount => _data.Tasks.Count(t => !t.IsCompleted);

    // --- ITaskRepository ---
    public IReadOnlyList<TaskItem> GetAll() => _data.Tasks.ToList();

    public void Add(TaskItem task)
    {
        _data.Tasks.Add(task);
        Save();
    }

    public bool Remove(Guid id)
    {
        var task = _data.Tasks.FirstOrDefault(t => t.Id == id);
        if (task == null) return false;
        _data.Tasks.Remove(task);
        Save();
        return true;
    }

    public void Save() => _storage.Save(_data);

    // --- ITaskManager ---
    public OperationResult AddTask(string title, TaskPriority priority, DateTime? deadline)
    {
        title = (title ?? string.Empty).Trim();

        if (title.Length == 0)
            return OperationResult.Fail("Введите название задачи.");
        if (title.Length > MaxTitleLength)
            return OperationResult.Fail($"Название слишком длинное (максимум {MaxTitleLength} символов).");
        if (!Enum.IsDefined(typeof(TaskPriority), priority))
            return OperationResult.Fail("Неизвестный приоритет.");
        if (deadline.HasValue && deadline.Value.Date < DateTime.Today)
            return OperationResult.Fail("Дедлайн не может быть в прошлом.");
        if (ActiveTaskCount >= MaxActive)
            return OperationResult.Fail(
                $"⛔ Лимит: не более {MaxActive} активных задач. Выполните или удалите одну из текущих, чтобы добавить новую.");

        Add(new TaskItem
        {
            Title = title,
            Priority = priority,
            Deadline = deadline?.Date
        });

        TasksChanged?.Invoke();
        return OperationResult.Ok();
    }

    public OperationResult CompleteTask(Guid id)
    {
        var task = _data.Tasks.FirstOrDefault(t => t.Id == id && !t.IsCompleted);
        if (task == null)
            return OperationResult.Fail("Задача не найдена.");

        task.IsCompleted = true;
        task.CompletedAt = DateTime.Now;

        var oldDone = _data.Tasks.Where(t => t.IsCompleted)
            .OrderByDescending(t => t.CompletedAt).Skip(KeepCompleted).ToList();
        foreach (var old in oldDone) _data.Tasks.Remove(old);

        Save();
        _statistics.RegisterTaskCompleted();
        TasksChanged?.Invoke();
        return OperationResult.Ok();
    }

    public OperationResult RemoveTask(Guid id)
    {
        if (!Remove(id))
            return OperationResult.Fail("Задача не найдена.");
        TasksChanged?.Invoke();
        return OperationResult.Ok();
    }
}