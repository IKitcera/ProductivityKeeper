using System.Diagnostics;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ProductivityKeeperDesktop;

/// <summary>
/// The Keeper page in a WebView2. Closing it only hides it to the tray: the page keeps
/// running, because the focus timer, its sounds and its sync live in that page.
/// </summary>
internal sealed class MainForm : Form
{
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly DesktopSettings _settings;
    private readonly LocalSite _site;
    private bool _exiting;

    public event Action<FocusState>? StateReceived;
    public event Action<FocusSwitch>? SwitchReceived;

    public bool IsReady { get; private set; }

    public MainForm(DesktopSettings settings, LocalSite site)
    {
        _settings = settings;
        _site = site;

        Text = "Productivity Keeper";
        Icon = TrayIcons.AppIcon();
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(420, 480);
        Size = new Size(settings.MainWidth, settings.MainHeight);
        Location = settings.MainX is int x && settings.MainY is int y && IsOnScreen(x, y)
            ? new Point(x, y)
            : CenterOfPrimary(Size);
        BackColor = Color.FromArgb(0x1b, 0x1c, 0x1f);
        _web.DefaultBackgroundColor = BackColor;

        Controls.Add(_web);
        // create the browser right away, even if the window starts hidden: the timer must run
        CreateHandle();
        _ = InitAsync();
    }

    private async Task InitAsync()
    {
        var options = new CoreWebView2EnvironmentOptions
        {
            // sounds without a click first; full-speed timers while the window is hidden
            AdditionalBrowserArguments =
                "--autoplay-policy=no-user-gesture-required " +
                "--disable-background-timer-throttling " +
                "--disable-renderer-backgrounding " +
                "--disable-backgrounding-occluded-windows",
        };
        var userData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ProductivityKeeper", "WebView2");

        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, userData, options);
            await _web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не вдалося запустити WebView2. Встанови Microsoft Edge WebView2 Runtime.\n\n" + ex.Message,
                "Productivity Keeper", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var core = _web.CoreWebView2;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDefaultContextMenusEnabled = true;
#if !DEBUG
        core.Settings.AreDevToolsEnabled = false;
#endif

        // the tray shows switches itself; the page's own notifications would double them
        core.PermissionRequested += (_, e) =>
        {
            if (e.PermissionKind == CoreWebView2PermissionKind.Notifications)
            {
                e.State = CoreWebView2PermissionState.Deny;
            }
        };

        // links out of the app open in the normal browser
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            OpenExternal(e.Uri);
        };
        core.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith(LocalSite.Origin, StringComparison.OrdinalIgnoreCase) &&
                !e.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) &&
                !e.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                OpenExternal(e.Uri);
            }
        };

        core.WebMessageReceived += (_, e) =>
        {
            string json;
            try { json = e.WebMessageAsJson; }
            catch (Exception) { return; }
            var (state, sw) = BridgeMessage.Parse(json);
            if (state != null) StateReceived?.Invoke(state);
            if (sw != null) SwitchReceived?.Invoke(sw);
        };

        if (!_site.HasClient)
        {
            core.NavigateToString(MissingClientPage(_site.Root));
            return;
        }

        _site.Attach(core);
        core.Navigate(LocalSite.Origin + _settings.StartPath);
        IsReady = true;
    }

    /// <summary>sends a command to the focus timer in the page</summary>
    public void SendCommand(string command)
    {
        if (!IsReady || _web.CoreWebView2 == null) return;
        _web.CoreWebView2.PostWebMessageAsJson(BridgeMessage.Command(command));
    }

    public void ShowAndFocus()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
        BringToFront();
    }

    public void ExitForReal()
    {
        _exiting = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveBounds();
        if (!_exiting && e.CloseReason == CloseReason.UserClosing)
        {
            // keep the page (and the timer) alive in the tray
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }

    private void SaveBounds()
    {
        if (WindowState != FormWindowState.Normal) return;
        _settings.MainX = Left;
        _settings.MainY = Top;
        _settings.MainWidth = Width;
        _settings.MainHeight = Height;
        _settings.Save();
    }

    private static void OpenExternal(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var u) ||
            (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps)) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception) { /* no default browser */ }
    }

    private static bool IsOnScreen(int x, int y) =>
        Screen.AllScreens.Any(s => s.WorkingArea.Contains(x + 40, y + 20));

    private static Point CenterOfPrimary(Size size)
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        return new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2);
    }

    private static string MissingClientPage(string root) => $$"""
        <!DOCTYPE html><html><body style="background:#1b1c1f;color:#eaeaec;font-family:Segoe UI,sans-serif;padding:32px">
        <h2>Немає зібраного сайту</h2>
        <p>Програма показує локальну копію Productivity Keeper, але не знайшла її тут:</p>
        <pre style="color:#9a9ca3">{{System.Net.WebUtility.HtmlEncode(root)}}</pre>
        <p>Збери клієнт і програму скриптом <code>ProductivityKeeperDesktop\publish.ps1</code>.</p>
        </body></html>
        """;
}
