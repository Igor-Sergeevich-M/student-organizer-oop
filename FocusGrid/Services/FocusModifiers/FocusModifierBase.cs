using FocusGrid.Interfaces;

namespace FocusGrid.Services.FocusModifiers;

public abstract class FocusModifierBase : IFocusModifier
{
    public abstract string Name { get; }
    public abstract string Description { get; }

    public virtual bool AllowsPause => true;
    public virtual bool RequiresResetWarning => false;
    public virtual bool RecordsInterruptedSession => false;
    public virtual bool UsesGrayscaleFilter => false;
    public virtual string ResetWarningText => "Сбросить таймер?";
}