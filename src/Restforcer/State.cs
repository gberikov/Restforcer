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
    public string[] CallApps { get; init; } = Restforcer.CallApps.Known.SelectMany(a => a.Processes).ToArray();

    /// <summary>Apps the user added, selected or not.</summary>
    public CustomApp[] CustomApps { get; init; } = [];

    /// <summary>Known apps the user could choose from when saving; the ones missing here are new and get selected.</summary>
    public string[]? OfferedApps { get; init; }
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

    public WarningStyle WarningStyle { get; set; }

    /// <summary>Before a break, when it starts and when it ends.</summary>
    public SoundStyle SoundStyle { get; set; }

    /// <summary>One per <see cref="SoundMoment"/>, used when the style is custom.</summary>
    public CustomSound[] CustomSounds { get; set; } = Sounds.DefaultCustom;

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
            var state = JsonSerializer.Deserialize<State>(File.ReadAllText(path), Json) ?? new State();
            state.Active = Repair(state.Active) ?? new Settings();
            state.Pending = Repair(state.Pending);
            if (state.CustomSounds?.Length != Sounds.DefaultCustom.Length || state.CustomSounds.Contains(null)) state.CustomSounds = Sounds.DefaultCustom;
            return state;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new State();
        }
    }

    /// <summary>Puts defaults in place of values that would crash the app at every start.</summary>
    private static Settings? Repair(Settings? settings)
    {
        if (settings is null) return null;
        var defaults = new Settings();
        var day = TimeSpan.FromDays(1);
        var usable = settings.Work > TimeSpan.Zero && settings.Work < day && settings.Break > TimeSpan.Zero && settings.Break < day;
        return Restforcer.CallApps.SelectNew(settings with
        {
            Work = usable ? settings.Work : defaults.Work,
            Break = usable ? settings.Break : defaults.Break,
            Counting = Enum.IsDefined(settings.Counting) ? settings.Counting : defaults.Counting,
            CallApps = settings.CallApps?.Where(process => process is not null).ToArray() ?? defaults.CallApps,
            CustomApps = settings.CustomApps?.Where(app => app?.Process is not null).ToArray() ?? defaults.CustomApps,
        });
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
