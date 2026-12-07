namespace FocusGrid.Services.FocusModifiers;

public class StrictFocusModifier : FocusModifierBase
{
    public override string Name => "Строгий";
    public override string Description =>
        "Без паузы. Экран становится чёрно-белым. Досрочный сброс = прерванная сессия в истории.";

    public override bool AllowsPause => false;
    public override bool RequiresResetWarning => true;
    public override bool RecordsInterruptedSession => true;
    public override bool UsesGrayscaleFilter => true;

    public override string ResetWarningText =>
        "Строгий режим: досрочный сброс будет записан как ПРЕРВАННАЯ сессия.\n\nВсё равно сбросить?";
}