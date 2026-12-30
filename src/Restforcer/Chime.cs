using System.IO;
using System.Media;
using System.Text;

namespace Restforcer;

/// <summary>A few bell notes. Made here, so there are no sound files to ship or to license.</summary>
public sealed record Chime(double Volume, params (double At, double Pitch)[] Notes)
{
    private const int Rate = 44100;
    private const double Ring = 1.8;
    private const double C5 = 523.25, E5 = 659.25, G5 = 783.99, C6 = 1046.5;

    public static readonly Chime Warning = new(0.4, (0, G5), (0.18, C6));
    public static readonly Chime BreakStart = new(0.5, (0, C6), (0.3, G5), (0.6, E5), (0.9, C5));

    /// <summary>Loud, and played twice, to be heard from another room.</summary>
    public static readonly Chime BreakEnd = new(0.9,
        (0, C5), (0.18, E5), (0.36, G5), (0.54, C6), (1.5, C5), (1.68, E5), (1.86, G5), (2.04, C6));

    /// <summary>Ends when the sound does.</summary>
    public Task Play() => Task.Run(() =>
    {
        using var player = new SoundPlayer(new MemoryStream(Wave()));
        player.PlaySync();
    });

    /// <summary>A mono 16-bit WAV file.</summary>
    public byte[] Wave()
    {
        var samples = new double[(int)((Notes.Max(n => n.At) + Ring) * Rate)];
        foreach (var (at, pitch) in Notes)
        {
            var start = (int)(at * Rate);
            for (var i = 0; i < Ring * Rate && start + i < samples.Length; i++)
            {
                var t = (double)i / Rate;
                var angle = 2 * Math.PI * pitch * t;
                // Starts and ends at silence, because a jump is heard as a click
                var envelope = Math.Min(1, t / 0.005) * Math.Exp(-3 * t) * (1 - t / Ring);
                samples[start + i] += envelope * (Math.Sin(angle) + 0.35 * Math.Sin(2 * angle) + 0.12 * Math.Sin(3 * angle));
            }
        }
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
