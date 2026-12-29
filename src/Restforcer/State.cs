using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Restforcer;

public enum Counting
{
    /// <summary>Work time runs from the last rest; time away from the computer counts as rest.</summary>
    Idle,

    /// <summary>Breaks fall on fixed minutes counted from midnight.</summary>
    Clock,
}

public sealed record Settings
{
    public TimeSpan Work { get; init; } = TimeSpan.FromMinutes(50);
    public TimeSpan Break { get; init; } = TimeSpan.FromMinutes(10);
    public Counting Counting { get; init; } = Counting.Idle;

    /// <summary>Process names without .exe. While one of them records audio, breaks don't block.</summary>
    public string[] CallApps { get; init; } =
    [
        "Zoom", "aomhost64", // aomhost64 is Zoom's audio host
        "Teams", "ms-teams", "ms-teams_modulehost",
        "chrome", "msedge", "firefox", "brave", "opera", "browser", // browser is Yandex Browser
        "Telegram", "WhatsApp", "WhatsApp.Root",
        "Discord", "Slack",
    ];
}

/// <summary>Everything that must survive a restart, so that killing the app or rebooting doesn't end a break.</summary>
public sealed class State
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public Settings Active { get; set; } = new();

    /// <summary>Saved settings waiting for the next break to end.</summary>
    public Settings? Pending { get; set; }

    /// <summary>One of <see cref="Strings.Languages"/>, or null to follow Windows.</summary>
    public string? Language { get; set; }

    /// <summary>Keeps the break screen black and dim, to protect OLED monitors from burn-in.</summary>
    public bool OledFriendly { get; set; }

    /// <summary>False until the user saves settings for the first time; the first save applies at once.</summary>
    public bool Configured { get; set; }

    public bool QuitRequested { get; set; }
    public DateTimeOffset? WorkStart { get; set; }
    public DateTimeOffset? BreakEnd { get; set; }

    /// <summary>Last input or call.</summary>
    public DateTimeOffset LastActive { get; set; }

    /// <summary>Last time the app was running; a gap means the computer was off or asleep.</summary>
    public DateTimeOffset LastSeen { get; set; }

    public static State Load(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<State>(File.ReadAllText(path), Json) ?? new State();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new State();
        }
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, Json));
            File.Move(path + ".tmp", path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Usually an antivirus holding the file; the next periodic save retries
        }
    }
}
