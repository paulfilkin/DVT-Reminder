using System;
using System.Threading;
using System.Windows;
using DVTReminder.Windows;

namespace DVTReminder;

/// <summary>
/// Starts one copy of the app per user session (issue 15).  The first copy holds a named mutex and listens on two
/// named events: Show, set by a second copy before it quits, and Exit, set by the installer and uninstaller so the
/// app closes cleanly before its files are replaced or removed.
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

    protected override void OnStartup(StartupEventArgs e)
    {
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
