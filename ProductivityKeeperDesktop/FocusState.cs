using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProductivityKeeperDesktop;

/// <summary>
/// What the focus page reports through window.chrome.webview.postMessage
/// (see focus-desktop-bridge in the Angular client).
/// </summary>
internal sealed class FocusState
{
    [JsonPropertyName("active")] public bool Active { get; set; }
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("color")] public string Color { get; set; } = "#4c8dff";
    [JsonPropertyName("clock")] public string Clock { get; set; } = "";
    /// <summary>seconds left in the block; null when open-ended</summary>
    [JsonPropertyName("remaining")] public double? Remaining { get; set; }
    [JsonPropertyName("running")] public bool Running { get; set; }
    [JsonPropertyName("warning")] public bool Warning { get; set; }
    [JsonPropertyName("finished")] public bool Finished { get; set; }
    [JsonPropertyName("waiting")] public bool Waiting { get; set; }
    [JsonPropertyName("inserted")] public bool Inserted { get; set; }
    [JsonPropertyName("next")] public string? Next { get; set; }

    public static readonly FocusState Idle = new();

    public Color BlockColor
    {
        get
        {
            try { return ColorTranslator.FromHtml(Color); }
            catch (Exception) { return System.Drawing.Color.FromArgb(0x4c, 0x8d, 0xff); }
        }
    }
}

/// <summary>a block switch, for the Windows notification</summary>
internal sealed class FocusSwitch
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("finished")] public bool Finished { get; set; }
    [JsonPropertyName("length")] public string? Length { get; set; }
}

internal static class BridgeMessage
{
    public static (FocusState? state, FocusSwitch? sw) Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("type", out var type)) return (null, null);
            return type.GetString() switch
            {
                "focus-state" => (root.GetProperty("state").Deserialize<FocusState>(), null),
                "focus-switch" => (null, root.Deserialize<FocusSwitch>()),
                _ => (null, null),
            };
        }
        catch (Exception)
        {
            return (null, null);
        }
    }

    public static string Command(string command) => JsonSerializer.Serialize(new { focusCommand = command });
}
