using System.IO;
using System.Media;
using System.Text;

namespace Restforcer;

/// <summary>
/// Electric chirps (notes that slide to another pitch) and soft waves (notes that hold theirs), with an echo.
/// Made here, so there are no sound files to ship or to license.
/// </summary>
public sealed record Chime(double Volume, params (double At, double Length, double From, double To)[] Notes)
{
    private const int Rate = 44100;
    private const double Echo = 0.13, Tail = 1;

    /// <summary>For 1, 2 and 3 minutes before a break: one more chirp each time, and a more uneasy wave.</summary>
    public static readonly Chime[] Warnings =
    [
        new(0.32, (0, 0.13, 240, 520), (0.17, 0.13, 240, 520), (0.34, 0.13, 260, 620), (0.42, 0.7, 311, 311), (0.42, 0.7, 440, 440)),
        new(0.27, (0, 0.13, 220, 440), (0.18, 0.13, 220, 440), (0.26, 0.7, 294, 294), (0.26, 0.7, 349, 349)),
        new(0.22, (0, 0.14, 196, 392), (0.08, 0.7, 294, 294), (0.08, 0.7, 392, 392))
    ];

    /// <summary>A device powering down.</summary>
    public static readonly Chime BreakStart = new(0.38,
        (0, 0.5, 392, 392), (0, 0.5, 262, 262), (0.35, 0.16, 520, 240), (0.45, 1.2, 262, 87), (0.45, 0.9, 131, 87));

    /// <summary>A device put on charge. The loudest, to be heard from another room.</summary>
    public static readonly Chime BreakEnd = new(0.8,
        (0, 0.22, 160, 640), (0.14, 1.2, 262, 262), (0.14, 1.2, 392, 392), (0.32, 1.8, 523.25, 523.25), (0.32, 1.8, 330, 330));

    /// <summary>Ends when the sound does.</summary>
    public Task Play() => Task.Run(() =>
    {
        using var player = new SoundPlayer(new MemoryStream(Wave()));
        player.PlaySync();
    });

    /// <summary>A mono 16-bit WAV file.</summary>
    public byte[] Wave()
    {
        var samples = new double[(int)((Notes.Max(n => n.At + n.Length) + Tail) * Rate)];
        foreach (var (at, length, from, to) in Notes)
        {
            var start = (int)(at * Rate);
            var angle = 0.0;
            for (var i = 0; i < length * Rate; i++)
            {
                var t = (double)i / Rate;
                // Starts and ends at silence, because a jump is heard as a click
                var envelope = Math.Pow(Math.Sin(Math.PI * Math.Min(0.5, Math.Min(t / Math.Min(0.24, length * 0.5), (length - t) / length))), 2);
                // The tremolo makes a chirp electric, two close pitches make a wave soft
                samples[start + i] += envelope * (from == to
                    ? 0.5 * (Math.Sin(angle) + Math.Sin(1.004 * angle)) + 0.1 * Math.Sin(2 * angle)
                    : 0.7 * (1 + 0.3 * Math.Sin(2 * Math.PI * 60 * t)) * Math.Sin(angle + 0.3 * Math.Sin(angle)));
                angle += 2 * Math.PI * from * Math.Pow(to / from, t / length) / Rate;
            }
        }
        var delay = (int)(Echo * Rate);
        for (var i = delay; i < samples.Length; i++) samples[i] += 0.3 * samples[i - delay];
        var scale = Volume * short.MaxValue / samples.Max(Math.Abs);

        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.ASCII);
        var size = samples.Length * sizeof(short);
        writer.Write("RIFF"u8);
        writer.Write(36 + size);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(Rate);
        writer.Write(Rate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(size);
        foreach (var sample in samples) writer.Write((short)(sample * scale));
        return stream.ToArray();
    }
}
