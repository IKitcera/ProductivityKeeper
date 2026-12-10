namespace ProductivityKeeperDesktop;

internal static class Program
{
    private const string MutexName = "ProductivityKeeperDesktop.SingleInstance";
    private const string ShowEventName = "ProductivityKeeperDesktop.Show";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out var isFirst);
        if (!isFirst)
        {
            // already running: ask that instance to show its window and quit
            try
            {
                using var show = EventWaitHandle.OpenExisting(ShowEventName);
                show.Set();
            }
            catch (WaitHandleCannotBeOpenedException) { }
            return;
        }

        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);

        ApplicationConfiguration.Initialize();
        var startHidden = Environment.GetCommandLineArgs().Contains("--hidden");
        using var context = new TrayApplicationContext(startHidden);

        // a second launch signals this event; bring the window up on the UI thread
        var waiter = ThreadPool.RegisterWaitForSingleObject(showEvent,
            (_, _) => context.ShowMainFromAnyThread(), null, Timeout.Infinite, false);

        Application.Run(context);
        waiter.Unregister(null);
    }
}
