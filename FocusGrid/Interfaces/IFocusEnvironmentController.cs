namespace FocusGrid.Interfaces;

public interface IFocusEnvironmentController
{
    // Пользователь включил опцию блокировки сайтов (нужны права администратора).
    bool BlockSitesEnabled { get; set; }
    bool IsAdministrator { get; }
    bool IsActive { get; }

    // Возвращает текст-уведомление (если что-то не удалось/нужна подсказка) или null.
    string? Activate(IFocusModifier modifier);

    // Безопасно откатывает всё, что было включено. Никогда не бросает исключений.
    void Deactivate();
}