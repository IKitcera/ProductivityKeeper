using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ProductivityKeeperDesktop;

/// <summary>Tray icons drawn at runtime: the block's color with the minutes left.</summary>
internal static class TrayIcons
{
    public static readonly Color Red = Color.FromArgb(0xff, 0x4d, 0x4f);
    private static readonly Color Grey = Color.FromArgb(0x9a, 0x9c, 0xa3);
    private static Icon? _app;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    /// <summary>idle / window icon: a ring with a dot</summary>
    public static Icon AppIcon()
    {
        return _app ??= Draw(32, g =>
        {
            using var ring = new Pen(Color.FromArgb(0x4c, 0x8d, 0xff), 4f);
            g.DrawEllipse(ring, 3, 3, 26, 26);
            using var dot = new SolidBrush(Color.FromArgb(0x35, 0xc9, 0x8c));
            g.FillEllipse(dot, 11, 11, 10, 10);
        });
    }

    /// <summary>a disc in the block color with the minutes left; red while warning</summary>
    public static Icon ForState(FocusState s, bool blinkOff)
    {
        if (!s.Active) return AppIcon();

        var fill = s.Warning ? (blinkOff ? Color.FromArgb(0x7a, 0x22, 0x24) : Red)
            : s.Running || s.Waiting ? s.BlockColor
            : Grey;
        var text = s.Finished ? "✓"
            : !s.Running && !s.Waiting ? "II"
            : MinutesText(s.Remaining);

        return Draw(32, g =>
        {
            using var brush = new SolidBrush(fill);
            g.FillEllipse(brush, 0, 0, 32, 32);
            if (text.Length == 0) return;

            var size = text.Length >= 3 ? 13f : text.Length == 2 ? 17f : 20f;
            using var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel);
            var ink = Luminance(fill) > 0.6 ? Color.FromArgb(0x1b, 0x1c, 0x1f) : Color.White;
            using var textBrush = new SolidBrush(ink);
            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, textBrush, new RectangleF(-2, 0, 36, 33), fmt);
        });
    }

    public static string MinutesText(double? remainingSeconds)
    {
        if (remainingSeconds is not double r) return "+";
        if (r < 60) return Math.Max(0, (int)Math.Ceiling(r)).ToString();
        var min = (int)Math.Ceiling(r / 60);
        return min < 100 ? min.ToString() : $"{min / 60}h";
    }

    /// <summary>swaps a tray icon and frees the old GDI handle</summary>
    public static void Replace(NotifyIcon tray, Icon next)
    {
        var old = tray.Icon;
        tray.Icon = next;
        if (old != null && !ReferenceEquals(old, _app) && !ReferenceEquals(old, next))
        {
            DestroyIcon(old.Handle);
            old.Dispose();
        }
    }

    private static Icon Draw(int size, Action<Graphics> paint)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);
            paint(g);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    private static double Luminance(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255;
}
