namespace FocusGrid.Models;

// Всё состояние приложения, которое сохраняется в один JSON-файл.
public class AppData
{
    public List<TaskItem> Tasks { get; set; } = new();
    public UserStatistics Statistics { get; set; } = new();
}