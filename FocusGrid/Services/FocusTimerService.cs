using System.Windows.Threading;
using FocusGrid.Interfaces;
using FocusGrid.Models;

namespace FocusGrid.Services;

public class FocusTimerService
{
    public static readonly IReadOnlyList<int> Presets = new[] { 15, 20 };

    private readonly IFocusEnvironmentController _environment;
    private readonly IStatisticsTracker _statistics;
    private readonly DispatcherTimer _timer;

    private IFocusModifier _modifier;
    private FocusSession? _current;
    private DateTime _endsAtUtc;
    private TimeSpan _remaining;

    public event Action? Changed;                    // тик или смена состояния
    public event Action<FocusSession>? SessionFinished;
    public event Action<string>? Notice;

    public FocusTimerService(IFocusEnvironmentController environment, IStatisticsTracker statistics,
        IFocusModifier defaultModifier)
    {
        _environment = environment;
        _statistics = statistics;
        _modifier = defaultModifier;
        PresetMinutes = Presets[0];
        _remaining = TimeSpan.FromMinutes(PresetMinutes);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += OnTick;
    }

    public FocusTimerState State { get; private set; } = FocusTimerState.Idle;
    public int PresetMinutes { get; private set; }
    public TimeSpan Remaining => _remaining;
    public IFocusModifier Modifier => _modifier;

    public double Progress
    {
        get
        {
            if (State == FocusTimerState.Idle) return 0;
            var total = TimeSpan.FromMinutes(PresetMinutes).TotalSeconds;
            return Math.Clamp(1 - _remaining.TotalSeconds / total, 0, 1);
        }
    }

    public bool NeedsResetConfirmation => State != FocusTimerState.Idle && _modifier.RequiresResetWarning;

    public OperationResult SetPreset(int minutes)
    {
        if (State != FocusTimerState.Idle) return OperationResult.Fail("Нельзя менять длительность во время сессии.");
        if (!Presets.Contains(minutes)) return OperationResult.Fail("Недопустимый пресет.");
        PresetMinutes = minutes;
        _remaining = TimeSpan.FromMinutes(minutes);
        Changed?.Invoke();
        return OperationResult.Ok();
    }

    public OperationResult SetModifier(IFocusModifier modifier)
    {
        if (State != FocusTimerState.Idle) return OperationResult.Fail("Нельзя менять режим во время сессии.");
        _modifier = modifier;
        Changed?.Invoke();
        return OperationResult.Ok();
    }

    public OperationResult Start()
    {
        if (State == FocusTimerState.Running) return OperationResult.Fail("Таймер уже идёт.");

        if (State == FocusTimerState.Idle)
        {
            _remaining = TimeSpan.FromMinutes(PresetMinutes);
            _current = new FocusSession
            {
                StartedAt = DateTime.Now,
                PlannedMinutes = PresetMinutes,
                ModeName = _modifier.Name
            };

            string? note = null;
            try { note = _environment.Activate(_modifier); }
            catch (Exception ex) { note = "Не удалось подготовить окружение: " + ex.Message; }
            if (note != null) Notice?.Invoke(note);
        }

        _endsAtUtc = DateTime.UtcNow + _remaining;
        State = FocusTimerState.Running;
        _timer.Start();
        Changed?.Invoke();
        return OperationResult.Ok();
    }

    public OperationResult Pause()
    {
        if (State != FocusTimerState.Running) return OperationResult.Fail("Таймер не запущен.");
        if (!_modifier.AllowsPause) return OperationResult.Fail($"В режиме «{_modifier.Name}» пауза недоступна.");

        _remaining = _endsAtUtc - DateTime.UtcNow;
        _timer.Stop();
        State = FocusTimerState.Paused;
        Changed?.Invoke();
        return OperationResult.Ok();
    }

    // Подтверждение пользователя (если оно нужно) спрашивает UI до вызова этого метода.
    public void Reset()
    {
        if (State == FocusTimerState.Idle)
        {
            _remaining = TimeSpan.FromMinutes(PresetMinutes);
            Changed?.Invoke();
            return;
        }

        bool record = _modifier.RecordsInterruptedSession;
        CloseSession(FocusSessionStatus.Interrupted, record);
        if (record) Notice?.Invoke("Сессия записана как прерванная.");
    }

    // Вызывается при закрытии окна: откатывает окружение и фиксирует прерванную сессию.
    public void Shutdown()
    {
        if (State != FocusTimerState.Idle)
            CloseSession(FocusSessionStatus.Interrupted, _modifier.RecordsInterruptedSession);
        else
        {
            try { _environment.Deactivate(); } catch { }
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _remaining = _endsAtUtc - DateTime.UtcNow;
        if (_remaining <= TimeSpan.Zero)
        {
            CloseSession(FocusSessionStatus.Completed, record: true);
            return;
        }
        Changed?.Invoke();
    }

    private void CloseSession(FocusSessionStatus status, bool record)
    {
        _timer.Stop();
        if (State == FocusTimerState.Running) _remaining = _endsAtUtc - DateTime.UtcNow;
        if (_remaining < TimeSpan.Zero) _remaining = TimeSpan.Zero;

        var total = TimeSpan.FromMinutes(PresetMinutes);
        var elapsed = total - _remaining;
        var session = _current;
        _current = null;

        State = FocusTimerState.Idle;
        _remaining = total;

        try { _environment.Deactivate(); } catch { }

        if (session != null)
        {
            session.EndedAt = DateTime.Now;
            session.Status = status;
            session.ActualMinutes = status == FocusSessionStatus.Completed
                ? session.PlannedMinutes
                : Math.Max(0, (int)elapsed.TotalMinutes);

            if (record) _statistics.RegisterSession(session);
            if (status == FocusSessionStatus.Completed) SessionFinished?.Invoke(session);
        }

        Changed?.Invoke();
    }
}