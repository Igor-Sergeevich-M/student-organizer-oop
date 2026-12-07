namespace FocusGrid.Interfaces;

// Стратегия режима фокуса. Новый режим = новый класс, существующий код не меняется.
public interface IFocusModifier
{
    string Name { get; }
    string Description { get; }
    bool AllowsPause { get; }
    bool RequiresResetWarning { get; }
    bool RecordsInterruptedSession { get; }
    bool UsesGrayscaleFilter { get; }
    string ResetWarningText { get; }
}