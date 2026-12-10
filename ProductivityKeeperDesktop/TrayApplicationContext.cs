using Microsoft.Win32;

namespace ProductivityKeeperDesktop;

/// <summary>
/// Owns the app's lifetime: the hidden-able main window (where the timer runs), the tray
/// icon with the minutes left, the always-on-top mini timer and the tray menu.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "ProductivityKeeper";

    private readonly DesktopSettings _settings = DesktopSettings.Load();
    private readonly MainForm _main;
    private readonly MiniTimerForm _mini = new();
    private readonly NotifyIcon _tray = new();
    private readonly System.Windows.Forms.Timer _pulseTimer = new() { Interval = 500 };
    private readonly SynchronizationContext _ui;

    private readonly ToolStripMenuItem _toggleItem = new("Пауза");
    private readonly ToolStripMenuItem _snoozeItem = new("Відкласти");
    private readonly ToolStripMenuItem _miniItem = new("Міні-таймер поверх вікон") { CheckOnClick = true };
    private readonly ToolStripMenuItem _autostartItem = new("Запускати з Windows") { CheckOnClick = true };

    private FocusState _state = FocusState.Idle;
    private string _iconKey = "";
    private bool _pulse;

    public TrayApplicationContext(bool startHidden)
    {
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        var site = new LocalSite(_settings.ResolveWebRoot());
        _main = new MainForm(_settings, site);
        _main.StateReceived += OnState;
        _main.SwitchReceived += OnSwitch;

        _mini.Command += c => _main.SendCommand(c);
        _mini.OpenMain += () => _main.ShowAndFocus();
        _mini.Moved += p =>
        {
            _settings.MiniX = p.X;
            _settings.MiniY = p.Y;
            _settings.Save();
        };
        PlaceMini();

        BuildTray();

        _pulseTimer.Tick += (_, _) =>
        {
            _pulse = !_pulse;
            _mini.Pulse(_pulse);
            UpdateIcon();
        };
        _pulseTimer.Start();

        if (_settings.MiniVisible) _mini.Show();
        if (!startHidden) _main.Show();
    }

    public void ShowMainFromAnyThread() => _ui.Post(_ => _main.ShowAndFocus(), null);

    // ---------------- page -> tray ----------------

    private void OnState(FocusState s)
    {
        _state = s;
        _mini.SetState(s);
        UpdateIcon();
        UpdateMenu();
        var tip = !s.Active ? "Productivity Keeper"
            : s.Finished ? "Focus: готово на сьогодні"
            : $"{s.Label} · {(s.Remaining == null ? "+" : "")}{s.Clock}{(s.Running || s.Waiting ? "" : " (пауза)")}";
        _tray.Text = tip.Length > 127 ? tip[..127] : tip;
    }

    private void OnSwitch(FocusSwitch sw)
    {
        // a Windows notification only when the page is out of sight; on screen, the page itself shows it
        if (_main.Visible && _main.WindowState != FormWindowState.Minimized && Form.ActiveForm == _main) return;
        var title = sw.Finished ? "Focus: день закрито" : $"→ {sw.Label}";
        var text = sw.Finished ? "Усі квоти на сьогодні виконано" : string.IsNullOrEmpty(sw.Length) ? "Новий блок" : sw.Length;
        _tray.ShowBalloonTip(5000, title, text, ToolTipIcon.None);
    }

    private void UpdateIcon()
    {
        var s = _state;
        var blinkOff = s.Warning && !_pulse;
        var key = !s.Active ? "idle"
            : $"{s.Color}|{s.Warning}|{blinkOff}|{s.Running}|{s.Waiting}|{s.Finished}|{TrayIcons.MinutesText(s.Remaining)}";
        if (key == _iconKey) return;
        _iconKey = key;
        TrayIcons.Replace(_tray, TrayIcons.ForState(s, blinkOff));
    }

    private void UpdateMenu()
    {
        var s = _state;
        var controllable = s.Active && !s.Finished && !s.Waiting;
        _toggleItem.Text = !s.Active || s.Finished ? "Почати день" : s.Running ? "Пауза" : "Продовжити";
        _toggleItem.Enabled = !s.Waiting;
        _snoozeItem.Enabled = controllable && !s.Inserted;
    }

    // ---------------- tray ----------------

    private void BuildTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Відкрити", null, (_, _) => _main.ShowAndFocus());
        menu.Items.Add(new ToolStripSeparator());

        _toggleItem.Click += (_, _) =>
        {
            var s = _state;
            _main.SendCommand(!s.Active || s.Finished ? "start" : s.Running ? "pause" : "resume");
        };
        menu.Items.Add(_toggleItem);

        foreach (var m in new[] { 1, 5, 30, 60 })
        {
            _snoozeItem.DropDownItems.Add($"+{m} хв", null, (_, _) => _main.SendCommand($"snooze{m}"));
        }
        menu.Items.Add(_snoozeItem);
        menu.Items.Add("Наступний блок", null, (_, _) => _main.SendCommand("skip"));
        menu.Items.Add(new ToolStripSeparator());

        _miniItem.Checked = _settings.MiniVisible;
        _miniItem.CheckedChanged += (_, _) =>
        {
            _settings.MiniVisible = _miniItem.Checked;
            _settings.Save();
            if (_miniItem.Checked) { PlaceMini(); _mini.Show(); }
            else _mini.Hide();
        };
        menu.Items.Add(_miniItem);

        _autostartItem.Checked = IsAutostart();
        _autostartItem.CheckedChanged += (_, _) => SetAutostart(_autostartItem.Checked);
        menu.Items.Add(_autostartItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Вийти", null, (_, _) => Exit());

        _tray.ContextMenuStrip = menu;
        _tray.Icon = TrayIcons.AppIcon();
        _tray.Text = "Productivity Keeper";
        _tray.Visible = true;
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) _main.ShowAndFocus();
        };
        _tray.BalloonTipClicked += (_, _) => _main.ShowAndFocus();
        UpdateMenu();
    }

    private void PlaceMini()
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        var x = _settings.MiniX ?? area.Right - _mini.Width - 16;
        var y = _settings.MiniY ?? area.Bottom - _mini.Height - 16;
        var visible = Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(new Rectangle(x, y, _mini.Width, _mini.Height)));
        _mini.Location = visible ? new Point(x, y) : new Point(area.Right - _mini.Width - 16, area.Bottom - _mini.Height - 16);
    }

    private static bool IsAutostart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string;
    }

    private static void SetAutostart(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.SetValue(RunValue, $"\"{Application.ExecutablePath}\" --hidden");
        else key.DeleteValue(RunValue, false);
    }

    private void Exit()
    {
        _pulseTimer.Stop();
        _tray.Visible = false;
        _mini.Close();
        _main.ExitForReal();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pulseTimer.Dispose();
            _tray.Dispose();
            _mini.Dispose();
            _main.Dispose();
        }
        base.Dispose(disposing);
    }
}
