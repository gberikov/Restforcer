using System.Windows.Media;
using System.Windows.Threading;

namespace Restforcer;

public enum SoundStyle
{
    Glass,
    Marimba,
    ElectricPiano,
    Kalimba,
    Spaceship,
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

public static class Sounds
{
    /// <summary>For files. The sounds made here are much shorter.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(15);

    public static CustomSound[] DefaultCustom => [.. Enum.GetValues<SoundMoment>().Select(_ => new CustomSound(SoundStyle.Glass))];

    public static Chime? Of(SoundStyle style, SoundMoment moment) => SoundThemes.Of(style)?[(int)moment];

    /// <summary>The warning for the time left before a break, or null when it is too early or too late for one.</summary>
    public static SoundMoment? Before(TimeSpan left) => Math.Ceiling(left.TotalMinutes) switch
    {
        1 => SoundMoment.OneMinute,
        2 => SoundMoment.TwoMinutes,
        3 => SoundMoment.ThreeMinutes,
        _ => null,
    };

    /// <summary>Ends when the sound does or is stopped.</summary>
    public static async Task Play(CustomSound sound, SoundMoment moment, CancellationToken stop = default)
    {
        // A file that is gone or broken must not hide the end of a break
        if (sound.File is { } file)
        {
            if (await PlayFile(file, moment == SoundMoment.BreakEnd ? 1 : 0.5, stop)) return;
            sound = new(SoundStyle.Glass);
        }
        if (Of(sound.Style, moment) is { } chime) await chime.Play(stop);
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
}
