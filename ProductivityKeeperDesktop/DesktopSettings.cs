using System.Text.Json;

namespace ProductivityKeeperDesktop;

/// <summary>Small per-user settings, %AppData%\ProductivityKeeper\desktop.json.</summary>
internal sealed class DesktopSettings
{
    /// <summary>route opened on start</summary>
    public string StartPath { get; set; } = "/focus";

    /// <summary>folder with the built client; empty = wwwroot next to the exe</summary>
    public string? WebRoot { get; set; }

    public bool MiniVisible { get; set; } = true;
    public int? MiniX { get; set; }
    public int? MiniY { get; set; }

    public int? MainX { get; set; }
    public int? MainY { get; set; }
    public int MainWidth { get; set; } = 900;
    public int MainHeight { get; set; } = 820;

    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ProductivityKeeper");

    private static string FilePath => Path.Combine(Folder, "desktop.json");

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static DesktopSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return JsonSerializer.Deserialize<DesktopSettings>(File.ReadAllText(FilePath)) ?? new DesktopSettings();
            }
        }
        catch (Exception) { /* broken file: start with defaults */ }
        return new DesktopSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception) { /* not worth crashing a timer over */ }
    }

    public string ResolveWebRoot()
    {
        return string.IsNullOrWhiteSpace(WebRoot)
            ? Path.Combine(AppContext.BaseDirectory, "wwwroot")
            : WebRoot;
    }
}
