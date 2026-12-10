using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ProductivityKeeperDesktop;

/// <summary>
/// A small always-on-top timer: block color, label, time left; its border pulses red
/// before a switch. Drag it anywhere; double-click opens the full window.
/// </summary>
internal sealed class MiniTimerForm : Form
{
    private static readonly Color Bg = Color.FromArgb(0x23, 0x25, 0x29);
    private static readonly Color Ink = Color.FromArgb(0xea, 0xea, 0xec);
    private static readonly Color Dim = Color.FromArgb(0x9a, 0x9c, 0xa3);

    private FocusState _state = FocusState.Idle;
    private bool _pulse;
    private Rectangle _toggleRect, _snoozeRect;
    private Rectangle? _hover;

    public event Action<string>? Command;
    public event Action? OpenMain;
    public event Action<Point>? Moved;

    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 0x2;

    public MiniTimerForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(260, 64);
        BackColor = Bg;
        DoubleBuffered = true;
        Text = "Focus";
        Region = RoundRegion(Size, 16);
    }

    // a tool window: no Alt+Tab entry, never steals focus when shown
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80 /* WS_EX_TOOLWINDOW */ | 0x08000000 /* WS_EX_NOACTIVATE */;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    public void SetState(FocusState state)
    {
        _state = state;
        Invalidate();
    }

    /// <summary>called twice a second by the tray context for the red pulse</summary>
    public void Pulse(bool on)
    {
        if (_pulse == on || !_state.Warning) { _pulse = on; return; }
        _pulse = on;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        var s = _state;
        var color = s.Active ? s.BlockColor : Dim;

        // border: block color, or pulsing red while warning
        var border = s.Warning ? (_pulse ? TrayIcons.Red : Color.FromArgb(0x8a, 0x2a, 0x2c)) : Blend(color, Bg, 0.45);
        using (var pen = new Pen(border, s.Warning ? 4f : 2f))
        using (var path = RoundPath(new Rectangle(1, 1, Width - 3, Height - 3), 15))
        {
            g.DrawPath(pen, path);
        }

        // dot
        using (var dot = new SolidBrush(color))
        {
            g.FillEllipse(dot, 14, 14, 10, 10);
        }

        using var labelFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        using var clockFont = new Font("Segoe UI Semibold", 17f, FontStyle.Bold);
        using var inkBrush = new SolidBrush(Ink);
        using var dimBrush = new SolidBrush(Dim);
        using var clockBrush = new SolidBrush(s.Warning ? TrayIcons.Red : (s.Running || !s.Active ? Ink : Dim));

        var label = !s.Active ? "Focus не запущено"
            : s.Finished ? "Готово на сьогодні"
            : s.Label.Length == 0 ? "Без назви" : s.Label;
        var labelRect = new RectangleF(30, 8, Width - 30 - 84, 18);
        using var ellipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        g.DrawString(label, labelFont, s.Active ? inkBrush : dimBrush, labelRect, ellipsis);

        var clock = !s.Active ? "—" : s.Finished ? "✓" : (s.Remaining == null ? "+" : "") + s.Clock;
        g.DrawString(clock, clockFont, clockBrush, 26, 25);

        // buttons on the right
        _toggleRect = new Rectangle(Width - 80, 16, 32, 32);
        _snoozeRect = new Rectangle(Width - 44, 16, 32, 32);
        if (s.Active && !s.Finished && !s.Waiting)
        {
            DrawButton(g, _toggleRect, s.Running ? "⏸" : "▶");
            if (!s.Inserted) DrawButton(g, _snoozeRect, "+5");
        }
    }

    private void DrawButton(Graphics g, Rectangle r, string text)
    {
        var hover = _hover == r;
        using var bg = new SolidBrush(hover ? Color.FromArgb(0x3a, 0x3d, 0x44) : Color.FromArgb(0x2e, 0x31, 0x37));
        g.FillEllipse(bg, r);
        using var font = new Font("Segoe UI", text.Length > 1 && text != "⏸" ? 8.5f : 10f, FontStyle.Bold);
        using var brush = new SolidBrush(Ink);
        using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, r, fmt);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Rectangle? hover = _toggleRect.Contains(e.Location) ? _toggleRect
            : _snoozeRect.Contains(e.Location) ? _snoozeRect : null;
        if (hover != _hover)
        {
            _hover = hover;
            Cursor = hover != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = null;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        var s = _state;
        var buttons = s.Active && !s.Finished && !s.Waiting;
        if (e.Button == MouseButtons.Left && buttons && _toggleRect.Contains(e.Location))
        {
            Command?.Invoke(s.Running ? "pause" : "resume");
            return;
        }
        if (e.Button == MouseButtons.Left && buttons && !s.Inserted && _snoozeRect.Contains(e.Location))
        {
            Command?.Invoke("snooze5");
            return;
        }
        if (e.Button == MouseButtons.Left && e.Clicks == 1)
        {
            // drag the borderless window
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            Moved?.Invoke(Location);
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        OpenMain?.Invoke();
        base.OnMouseDoubleClick(e);
    }

    private static Color Blend(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R * t + b.R * (1 - t)), (int)(a.G * t + b.G * (1 - t)), (int)(a.B * t + b.B * (1 - t)));

    private static GraphicsPath RoundPath(Rectangle r, int radius)
    {
        var d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static Region RoundRegion(Size size, int radius)
    {
        using var path = RoundPath(new Rectangle(0, 0, size.Width, size.Height), radius);
        return new Region(path);
    }
}
