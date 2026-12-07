using System.Globalization;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FocusGrid.Interfaces;
using FocusGrid.Models;
using FocusGrid.Services;

namespace FocusGrid.UI;

public partial class MainWindow : Window
{
    private readonly ITaskManager _tasks;
    private readonly ITaskRepository _repository;
    private readonly FocusTimerService _timer;
    private readonly IStatisticsTracker _stats;
    private readonly IQuoteProvider _quotes;
    private readonly IFocusEnvironmentController _environment;

    private TaskPriority _newPriority = TaskPriority.Medium;

    public MainWindow(
        ITaskManager tasks,
        ITaskRepository repository,
        FocusTimerService timer,
        IStatisticsTracker stats,
        IQuoteProvider quotes,
        IFocusEnvironmentController environment,
        IReadOnlyList<IFocusModifier> modifiers)
    {
        InitializeComponent();

        _tasks = tasks;
        _repository = repository;
        _timer = timer;
        _stats = stats;
        _quotes = quotes;
        _environment = environment;

        BuildTimerControls(modifiers);

        _tasks.TasksChanged += RefreshTasks;
        _stats.Changed += RefreshStats;
        _timer.Changed += RefreshTimer;
        _timer.SessionFinished += OnSessionFinished;
        _timer.Notice += message => TimerNotice.Text = message;
        Closing += (_, _) => _timer.Shutdown();

        UpdatePriorityButton();
        ModeDescription.Text = _timer.Modifier.Description;
        QuoteText.Text = _quotes.GetQuote();
        RefreshTasks();
        RefreshStats();
        RefreshTimer();
    }

    // ---------- построение элементов управления таймера ----------
    private void BuildTimerControls(IReadOnlyList<IFocusModifier> modifiers)
    {
        var pill = (Style)FindResource("Pill");

        foreach (var minutes in FocusTimerService.Presets)
        {
            var rb = new RadioButton
            {
                Content = $"{minutes} мин",
                Tag = minutes,
                GroupName = "Preset",
                Style = pill,
                IsChecked = minutes == _timer.PresetMinutes
            };
            rb.Checked += OnPresetChecked;
            PresetPanel.Children.Add(rb);
        }

        foreach (var modifier in modifiers)
        {
            var rb = new RadioButton
            {
                Content = modifier.Name,
                Tag = modifier,
                GroupName = "Mode",
                Style = pill,
                IsChecked = ReferenceEquals(modifier, _timer.Modifier)
            };
            rb.Checked += OnModeChecked;
            ModePanel.Children.Add(rb);
        }
    }

    private void OnPresetChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: int minutes })
        {
            var result = _timer.SetPreset(minutes);
            if (!result.Success) TimerNotice.Text = result.Message;
        }
    }

    private void OnModeChecked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { Tag: IFocusModifier modifier })
        {
            var result = _timer.SetModifier(modifier);
            if (result.Success) ModeDescription.Text = modifier.Description;
            else TimerNotice.Text = result.Message;
        }
    }

    // ---------- задачи ----------
    private void RefreshTasks()
    {
        TaskList.ItemsSource = _repository.GetAll()
            .Where(t => !t.IsCompleted)
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.Deadline ?? DateTime.MaxValue)
            .ThenBy(t => t.CreatedAt)
            .Select(t => new TaskRow(t))
            .ToList();

        TaskCounter.Text = $"{_tasks.ActiveTaskCount} / {_tasks.MaxActiveTasks}";
    }

    private void OnAddTask(object sender, RoutedEventArgs e)
    {
        DateTime? deadline = null;
        var raw = DeadlineBox.Text.Trim();
        if (raw.Length > 0)
        {
            if (!DateTime.TryParse(raw, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var parsed))
            {
                TaskMessage.Text = "Дедлайн: введите дату в формате дд.мм.гггг.";
                return;
            }
            deadline = parsed.Date;
        }

        var result = _tasks.AddTask(TitleBox.Text, _newPriority, deadline);
        if (result.Success)
        {
            TitleBox.Clear();
            DeadlineBox.Clear();
            TaskMessage.Text = string.Empty;
            TitleBox.Focus();
        }
        else
        {
            TaskMessage.Text = result.Message;
        }
    }

    private void OnTitleKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) OnAddTask(sender, e);
    }

    private void OnDeadlineChanged(object sender, TextChangedEventArgs e)
    {
        DeadlineHint.Visibility = DeadlineBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnPriorityClick(object sender, RoutedEventArgs e)
    {
        _newPriority = _newPriority switch
        {
            TaskPriority.Low => TaskPriority.Medium,
            TaskPriority.Medium => TaskPriority.High,
            _ => TaskPriority.Low
        };
        UpdatePriorityButton();
    }

    private void UpdatePriorityButton()
    {
        PriorityButton.Content = $"ПРИОРИТЕТ: {TaskRow.PriorityName(_newPriority)}";
        PriorityButton.Background = TaskRow.PriorityBrushFor(_newPriority);
    }

    private void OnTaskCheckClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Guid id })
        {
            var result = _tasks.CompleteTask(id);
            TaskMessage.Text = result.Success ? string.Empty : result.Message;
            RefreshTasks();
        }
    }

    private void OnTaskDeleteClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: Guid id })
        {
            var result = _tasks.RemoveTask(id);
            TaskMessage.Text = result.Success ? string.Empty : result.Message;
        }
    }

    // ---------- таймер ----------
    private void RefreshTimer()
    {
        var secondsLeft = (int)Math.Ceiling(_timer.Remaining.TotalSeconds);
        TimerText.Text = $"{secondsLeft / 60:00}:{secondsLeft % 60:00}";
        TimerProgress.Value = _timer.Progress;

        var state = _timer.State;
        bool idle = state == FocusTimerState.Idle;

        StartButton.IsEnabled = state != FocusTimerState.Running;
        StartButton.Content = state == FocusTimerState.Paused ? "ПРОДОЛЖИТЬ" : "СТАРТ";
        PauseButton.IsEnabled = state == FocusTimerState.Running && _timer.Modifier.AllowsPause;
        ResetButton.IsEnabled = !idle;

        PresetPanel.IsEnabled = idle;
        ModePanel.IsEnabled = idle;
        SiteBlockBox.IsEnabled = idle;

        (TimerState.Text, TimerState.Foreground) = state switch
        {
            FocusTimerState.Running => ("ФОКУС", (Brush)FindResource("AcidBrush")),
            FocusTimerState.Paused => ("ПАУЗА", (Brush)FindResource("CyanBrush")),
            _ => ("ГОТОВ", (Brush)FindResource("MutedBrush"))
        };
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        bool wasIdle = _timer.State == FocusTimerState.Idle;
        TimerNotice.Text = string.Empty;
        var result = _timer.Start();
        if (!result.Success) TimerNotice.Text = result.Message;
        else if (wasIdle) QuoteText.Text = _quotes.GetQuote();
    }

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        var result = _timer.Pause();
        if (!result.Success) TimerNotice.Text = result.Message;
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        if (_timer.NeedsResetConfirmation)
        {
            var answer = MessageBox.Show(this, _timer.Modifier.ResetWarningText, "Досрочный сброс",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes) return;
        }
        TimerNotice.Text = string.Empty;
        _timer.Reset();
    }

    private void OnSessionFinished(FocusSession session)
    {
        SystemSounds.Exclamation.Play();
        TimerNotice.Text = $"✔ Сессия завершена: +{session.ActualMinutes} мин фокуса.";
        QuoteText.Text = _quotes.GetQuote();
        Activate();
    }

    private void OnSiteBlockClick(object sender, RoutedEventArgs e)
    {
        _environment.BlockSitesEnabled = SiteBlockBox.IsChecked == true;
        if (_environment.BlockSitesEnabled && !_environment.IsAdministrator)
        {
            TimerNotice.Text = "Приложение запущено без прав администратора: сайты блокироваться не будут. " +
                               "Перезапустите его от имени администратора.";
        }
        else
        {
            TimerNotice.Text = string.Empty;
        }
    }

    // ---------- статистика и цитаты ----------
    private void RefreshStats()
    {
        var s = _stats.Statistics;
        StatTasksToday.Text = s.CompletedTasksToday.ToString();
        StatTasksTotal.Text = s.TotalCompletedTasks.ToString();
        StatFocusTotal.Text = s.TotalFocusMinutes.ToString();

        TextTasksProgress.Text = $"Задачи: {s.CompletedTasksToday} / {s.DailyTaskGoal}";
        ProgressTasks.Value = _stats.TaskGoalProgress;
        TextFocusProgress.Text = $"Фокус: {s.FocusMinutesToday} / {s.DailyFocusMinutesGoal} мин";
        ProgressFocus.Value = _stats.FocusGoalProgress;

        var recent = _stats.GetRecentSessions(5).Select(x => new SessionRow(x)).ToList();
        HistoryList.ItemsSource = recent;
        HistoryEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnQuoteClick(object sender, RoutedEventArgs e) => QuoteText.Text = _quotes.GetQuote();
}