using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DVTReminder.Helpers;
using DVTReminder.Windows;

namespace DVTReminder;

/// <summary>
/// Starts one copy of the app per user session (issue 15).  The first copy holds a named mutex and listens on two
/// named events: Show, set by a second copy before it quits, and Exit, set by the installer and uninstaller so the
/// app closes cleanly before its files are replaced or removed.  It also logs unexpected errors and keeps the app
/// running where it can (issue 12).
/// </summary>
public partial class App : System.Windows.Application
{
    /// <summary>
    /// The mutex name, from the installer's AppId.  DVTReminder.iss names the same mutex in AppMutex and sets the
    /// exit event below, so all three must change together.
    /// </summary>
    public const string InstanceName = "DVTReminder-7D4E8F2A-5B3C-4A91-B8E6-2F1D9C7A4E53";
    private const string ShowEventName = InstanceName + "-Show";
    private const string ExitEventName = InstanceName + "-Exit";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _showEvent;
    private EventWaitHandle? _exitEvent;
    private RegisteredWaitHandle? _showWait;
    private RegisteredWaitHandle? _exitWait;

    // Unexpected errors (issue 12): the user is told about the first one in a session; all are logged.
    private bool _started;
    private static bool _errorShown;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

        base.OnStartup(e);

        var mutex = new Mutex(initiallyOwned: true, InstanceName, out bool createdNew);
        if (!createdNew)
        {
            // Another copy is running: ask it to say so, and quit without a window.
            mutex.Dispose();
            try
            {
                using var show = EventWaitHandle.OpenExisting(ShowEventName);
                show.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // The other copy is still starting and hasn't made its events yet.
            }

            Shutdown();
            return;
        }

        _instanceMutex = mutex;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName);

        var window = new MainWindow();

        // The waits run on the thread pool; the window is only touched on the UI thread.
        _showWait = ThreadPool.RegisterWaitForSingleObject(_showEvent,
            (_, _) => Dispatcher.BeginInvoke(new Action(window.ShowAlreadyRunning)),
            null, Timeout.Infinite, executeOnlyOnce: false);
        _exitWait = ThreadPool.RegisterWaitForSingleObject(_exitEvent,
            (_, _) => Dispatcher.BeginInvoke(new Action(window.ExitApplication)),
            null, Timeout.Infinite, executeOnlyOnce: true);

        window.Show();
        _started = true;
        Log.Info("Started");
    }

    /// <summary>
    /// Tells the user something failed, in plain words, and where the details are.  Owned by the reminder window
    /// when it is showing, so it can't open behind it.  The caller logs the error first.
    /// </summary>
    public static void ShowError(string firstLine)
    {
        var text = $"{firstLine}\n\nDetails were saved to:\n{Log.Folder}";
        var owner = Current?.MainWindow;
        if (owner != null && owner.IsVisible)
            MessageBox.Show(owner, text, "DVT Reminder", MessageBoxButton.OK, MessageBoxImage.Warning);
        else
            MessageBox.Show(text, "DVT Reminder", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    // The UI thread, where the timers and clicks run
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;

        if (!_started)
        {
            // The window and tray icon don't exist yet, so there is nothing to keep running.
            Log.Error("Unexpected error while starting; the app is closing", e.Exception);
            ShowError("DVT Reminder couldn't start.");
            Shutdown();
            return;
        }

        ReportError("Unexpected error; the app kept running", e.Exception);
    }

    /// <summary>
    /// Logs an unexpected error the app carries on from, and tells the user if it is the first in this session.
    /// Used by the handler above and by MainWindow's timer ticks.
    /// </summary>
    public static void ReportError(string context, Exception exception)
    {
        Log.Error(context, exception);
        if (_errorShown)
            return;

        _errorShown = true;
        ShowError("Something went wrong in DVT Reminder.  It will keep running.");
    }

    // Any other thread: the process ends after this, so it can only be logged
    private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Log.Error("Unexpected error on a background thread; the app is closing", e.ExceptionObject as Exception);
    }

    private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Warning("Unobserved error in a background task", e.Exception);
        e.SetObserved();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _showWait?.Unregister(null);
        _exitWait?.Unregister(null);
        _showEvent?.Dispose();
        _exitEvent?.Dispose();

        if (_instanceMutex != null)
        {
            _instanceMutex.ReleaseMutex();
            _instanceMutex.Dispose();
        }

        base.OnExit(e);
    }
}
