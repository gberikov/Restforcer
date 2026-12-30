using System.IO;
using System.Media;
using System.Text;

namespace Restforcer;

/// <summary>What a note sounds like.</summary>
/// <param name="Echo">Seconds between a sound and its echo.</param>
/// <param name="Bend">How many times faster than the note its pitch arrives.</param>
/// <param name="Voice">
/// The sample at a second of a note with a length and an angle of its wave; the last one tells whether the pitch slides.
/// It must start and end at silence, because a jump is heard as a click.
/// </param>
public sealed record Timbre(double Echo, double Bend, Func<double, double, double, bool, double> Voice);

/// <summary>A few notes, each of which can slide to another pitch. Made here, so there are no sound files to ship or to license.</summary>
public sealed record Chime(Timbre Timbre, double Volume, params (double At, double Length, double From, double To)[] Notes)
{
    private const int Rate = 44100, Header = 44;

    /// <summary>Seconds for the echo to fade.</summary>
    private const double Tail = 1;

    /// <summary>Ends when the sound does. Windows plays one such sound at a time, so a new one cuts this one off.</summary>
    public async Task Play(CancellationToken stop = default)
    {
        var wave = await Task.Run(Wave);
        if (stop.IsCancellationRequested) return;
        using var player = new SoundPlayer(new MemoryStream(wave));
        // At once, not after the wait: by then it would stop the sound that came next
        using var stopping = stop.Register(player.Stop);
        player.Play();
        var length = TimeSpan.FromSeconds((double)(wave.Length - Header) / sizeof(short) / Rate);
        await Task.Delay(length, stop).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
    }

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
                samples[start + i] += Timbre.Voice(t, length, angle, from != to);
                angle += 2 * Math.PI * from * Math.Pow(to / from, Math.Min(1, Timbre.Bend * t / length)) / Rate;
            }
        }
        var delay = (int)(Timbre.Echo * Rate);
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
