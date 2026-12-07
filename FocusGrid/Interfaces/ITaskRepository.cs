using FocusGrid.Models;

namespace FocusGrid.Interfaces;

public interface ITaskRepository
{
    IReadOnlyList<TaskItem> GetAll();
    void Add(TaskItem task);
    bool Remove(Guid id);
    void Save();
}