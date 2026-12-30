using System.Windows.Media;
using System.Windows.Threading;

namespace Restforcer;

public enum SoundStyle
{
    Electric,
    Drops,
    Synthesizer,

    /// <summary>A sound of its own for every moment.</summary>
    Custom,
    Off,
}

public enum SoundMoment
{
    ThreeMinutes,
    TwoMinutes,
    OneMinute,
    BreakStart,
    BreakEnd,
}

/// <summary>One sound of the custom theme: a file, or the same moment of another theme.</summary>
public sealed record CustomSound(SoundStyle Style, string? File = null);

/// <summary>
/// The themes. In each of them the warnings get more uneasy, a break starts like a device powering down and ends like one put on
/// charge. The end is the loudest, to be heard from another room.
/// </summary>
public static class Sounds
{
    /// <summary>For files. The sounds made here are much shorter.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(15);

    private const double G2 = 98, C3 = 130.81, G3 = 196, A3 = 220, C4 = 261.63, D4 = 293.66, Eb4 = 311.13, E4 = 329.63, F4 = 349.23,
        G4 = 392, C5 = 523.25;

    /// <summary>Electric chirps (notes that slide to another pitch), then soft waves (notes that hold theirs).</summary>
    private static readonly Timbre Electricity = new(Echo: 0.13, Bend: 1, (t, length, angle, slides) =>
        Swell(t, length, Math.Min(0.24, length * 0.5)) * (slides
            ? 0.7 * (1 + 0.3 * Math.Sin(2 * Math.PI * 60 * t)) * Math.Sin(angle + 0.3 * Math.Sin(angle))
            : 0.5 * (Math.Sin(angle) + Math.Sin(1.004 * angle)) + 0.1 * Math.Sin(2 * angle)));

    /// <summary>Every note bends quickly to another pitch and dies away.</summary>
    private static readonly Timbre Water = new(Echo: 0.19, Bend: 2, (t, length, angle, _) =>
        Math.Min(1, t / 0.015) * Math.Pow(1 - t / length, 2) * (Math.Sin(angle) + 0.12 * Math.Sin(2 * angle)));

    private static readonly Timbre Synth = new(Echo: 0.13, Bend: 1, (t, length, angle, _) =>
        Swell(t, length, 0.05) * Math.Sin(angle + 0.35 * Math.Exp(-6 * t) * Math.Sin(angle)));

    // Every theme is in the order of SoundMoment
    private static readonly Chime[] Electric =
    [
        new(Electricity, 0.22, (0, 0.14, 196, 392), (0.08, 0.7, 294, 294), (0.08, 0.7, 392, 392)),
        new(Electricity, 0.27, (0, 0.13, 220, 440), (0.18, 0.13, 220, 440), (0.26, 0.7, 294, 294), (0.26, 0.7, 349, 349)),
        new(Electricity, 0.32, (0, 0.13, 240, 520), (0.17, 0.13, 240, 520), (0.34, 0.13, 260, 620), (0.42, 0.7, 311, 311), (0.42, 0.7, 440, 440)),
        new(Electricity, 0.38, (0, 0.5, 392, 392), (0, 0.5, 262, 262), (0.35, 0.16, 520, 240), (0.45, 1.2, 262, 87), (0.45, 0.9, 131, 87)),
        new(Electricity, 0.8, (0, 0.22, 160, 640), (0.14, 1.2, 262, 262), (0.14, 1.2, 392, 392), (0.32, 1.8, C5, C5), (0.32, 1.8, 330, 330)),
    ];

    private static readonly Chime[] Drops =
    [
        new(Water, 0.22, (0, 0.3, 220, 262), (0.22, 0.45, 294, 349)),
        new(Water, 0.27, (0, 0.3, 270, 330), (0.2, 0.3, 270, 330), (0.4, 0.45, 330, 392)),
        new(Water, 0.32, (0, 0.3, 300, 360), (0.16, 0.3, 360, 430), (0.32, 0.3, 300, 360), (0.48, 0.45, 360, 510)),
        new(Water, 0.38, (0, 0.35, 392, 330), (0.22, 0.35, 330, 262), (0.44, 0.35, 262, 196), (0.7, 0.9, 196, 98)),
        new(Water, 0.8, (0, 0.3, 175, 220), (0.16, 0.3, 220, 262), (0.32, 0.3, 262, 330), (0.48, 0.3, 330, 392), (0.7, 1.6, 494, C5), (0.7, 1.6, 330, 330)),
    ];

    private static readonly Chime[] Synthesizer =
    [
        new(Synth, 0.2, (0, 0.16, G3, G3), (0.18, 0.35, D4, D4)),
        new(Synth, 0.25, (0, 0.14, D4, D4), (0.17, 0.14, D4, D4), (0.34, 0.3, F4, F4)),
        new(Synth, 0.3, (0, 0.14, A3, A3), (0.15, 0.14, Eb4, Eb4), (0.3, 0.14, A3, A3), (0.45, 0.3, Eb4, Eb4)),
        new(Synth, 0.35, (0, 0.16, G4, G4), (0.15, 0.16, Eb4, Eb4), (0.3, 1.1, C4, G2)),
        new(Synth, 0.8, (0, 0.8, C3, C4), (0.72, 0.16, E4, E4), (0.87, 0.16, G4, G4), (1.02, 1.2, C5, C5), (1.02, 1.2, G4, G4)),
    ];

    public static CustomSound[] DefaultCustom => [.. Enum.GetValues<SoundMoment>().Select(_ => new CustomSound(SoundStyle.Electric))];

    public static Chime? Of(SoundStyle style, SoundMoment moment) => style switch
    {
        SoundStyle.Off => null,
        SoundStyle.Drops => Drops[(int)moment],
        SoundStyle.Synthesizer => Synthesizer[(int)moment],
        _ => Electric[(int)moment],
    };

    /// <summary>Ends when the sound does. Only a file can be stopped earlier.</summary>
    public static async Task Play(CustomSound sound, SoundMoment moment, CancellationToken stop = default)
    {
        // A file that is gone or broken must not hide the end of a break
        if (sound.File is { } file)
        {
            if (await PlayFile(file, moment == SoundMoment.BreakEnd ? 1 : 0.5, stop)) return;
            sound = new(SoundStyle.Electric);
        }
        if (Of(sound.Style, moment) is { } chime) await chime.Play();
    }

    /// <summary>On a thread of its own, because starting the media player can hold up the input hooks.</summary>
    private static Task<bool> PlayFile(string file, double volume, CancellationToken stop)
    {
        var played = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            void End(bool ok)
            {
                played.TrySetResult(ok);
                dispatcher.InvokeShutdown();
            }
            // Some editions of Windows have no media player; that error can also come later
            dispatcher.UnhandledException += (_, e) =>
            {
                e.Handled = true;
                End(false);
            };
            dispatcher.BeginInvoke(() =>
            {
                var player = new MediaPlayer { Volume = volume };
                dispatcher.ShutdownStarted += (_, _) => player.Close();
                player.MediaEnded += (_, _) => End(true);
                player.MediaFailed += (_, _) => End(false);
                new DispatcherTimer(Longest, DispatcherPriority.Normal, (_, _) => End(true), dispatcher).Start();
                player.Open(new Uri(file));
                player.Play();
            });
            using var stopping = stop.Register(() => dispatcher.BeginInvoke(() => End(true)));
            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return played.Task;
    }

    /// <summary>Rises for the given time and falls for the whole length of the note.</summary>
    private static double Swell(double t, double length, double rise) =>
        Math.Pow(Math.Sin(Math.PI * Math.Min(0.5, Math.Min(t / rise, (length - t) / length))), 2);
}