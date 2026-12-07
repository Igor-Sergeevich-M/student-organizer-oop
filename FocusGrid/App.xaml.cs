using System.Windows;
using FocusGrid.Interfaces;
using FocusGrid.Models;
using FocusGrid.Services;
using FocusGrid.Services.FocusModifiers;
using FocusGrid.Storage;
using FocusGrid.UI;

namespace FocusGrid;

public partial class App : Application
{
    private IFocusEnvironmentController? _environment;

    // Единственное место, где собираются все зависимости (композиция).
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        IStorageService storage = new JsonStorageService();
        AppData data = storage.Load();

        var statistics = new StatisticsService(data, storage);
        var tasks = new TaskService(data, storage, statistics);
        IQuoteProvider quotes = new QuoteService();

        _environment = new DistractionBlockerService();
        _environment.Deactivate(); // убирает хвосты блокировки, если прошлый запуск упал

        var modifiers = new List<IFocusModifier> { new SoftFocusModifier(), new StrictFocusModifier() };
        var timer = new FocusTimerService(_environment, statistics, modifiers[0]);

        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            try { _environment?.Deactivate(); } catch { }
            MessageBox.Show("Произошла ошибка: " + args.Exception.Message + "\nПриложение продолжит работу.",
                "FocusGrid", MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { _environment?.Deactivate(); } catch { }
        };

        var window = new MainWindow(tasks, tasks, timer, statistics, quotes, _environment, modifiers);
        MainWindow = window;
        window.Show();
    }
}