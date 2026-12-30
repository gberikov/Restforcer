namespace Restforcer;

public enum SoundStyle
{
    Electric,
    Drops,
    Synthesizer,
    Off,
}

/// <param name="Warnings">For 1, 2 and 3 minutes before a break: the closer it is, the more uneasy.</param>
/// <param name="BreakStart">Like a device powering down.</param>
/// <param name="BreakEnd">Like a device put on charge. The loudest, to be heard from another room.</param>
public sealed record SoundSet(Chime[] Warnings, Chime BreakStart, Chime BreakEnd)
{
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

    private static readonly SoundSet Electric = new(
        [
            new(Electricity, 0.32, (0, 0.13, 240, 520), (0.17, 0.13, 240, 520), (0.34, 0.13, 260, 620), (0.42, 0.7, 311, 311), (0.42, 0.7, 440, 440)),
            new(Electricity, 0.27, (0, 0.13, 220, 440), (0.18, 0.13, 220, 440), (0.26, 0.7, 294, 294), (0.26, 0.7, 349, 349)),
            new(Electricity, 0.22, (0, 0.14, 196, 392), (0.08, 0.7, 294, 294), (0.08, 0.7, 392, 392)),
        ],
        new(Electricity, 0.38, (0, 0.5, 392, 392), (0, 0.5, 262, 262), (0.35, 0.16, 520, 240), (0.45, 1.2, 262, 87), (0.45, 0.9, 131, 87)),
        new(Electricity, 0.8, (0, 0.22, 160, 640), (0.14, 1.2, 262, 262), (0.14, 1.2, 392, 392), (0.32, 1.8, C5, C5), (0.32, 1.8, 330, 330)));

    private static readonly SoundSet Drops = new(
        [
            new(Water, 0.32, (0, 0.3, 300, 360), (0.16, 0.3, 360, 430), (0.32, 0.3, 300, 360), (0.48, 0.45, 360, 510)),
            new(Water, 0.27, (0, 0.3, 270, 330), (0.2, 0.3, 270, 330), (0.4, 0.45, 330, 392)),
            new(Water, 0.22, (0, 0.3, 220, 262), (0.22, 0.45, 294, 349)),
        ],
        new(Water, 0.38, (0, 0.35, 392, 330), (0.22, 0.35, 330, 262), (0.44, 0.35, 262, 196), (0.7, 0.9, 196, 98)),
        new(Water, 0.8, (0, 0.3, 175, 220), (0.16, 0.3, 220, 262), (0.32, 0.3, 262, 330), (0.48, 0.3, 330, 392), (0.7, 1.6, 494, C5), (0.7, 1.6, 330, 330)));

    private static readonly SoundSet Synthesizer = new(
        [
            new(Synth, 0.3, (0, 0.14, A3, A3), (0.15, 0.14, Eb4, Eb4), (0.3, 0.14, A3, A3), (0.45, 0.3, Eb4, Eb4)),
            new(Synth, 0.25, (0, 0.14, D4, D4), (0.17, 0.14, D4, D4), (0.34, 0.3, F4, F4)),
            new(Synth, 0.2, (0, 0.16, G3, G3), (0.18, 0.35, D4, D4)),
        ],
        new(Synth, 0.35, (0, 0.16, G4, G4), (0.15, 0.16, Eb4, Eb4), (0.3, 1.1, C4, G2)),
        new(Synth, 0.8, (0, 0.8, C3, C4), (0.72, 0.16, E4, E4), (0.87, 0.16, G4, G4), (1.02, 1.2, C5, C5), (1.02, 1.2, G4, G4)));

    /// <summary>In the order they are heard.</summary>
    public Chime[] All => [Warnings[2], Warnings[1], Warnings[0], BreakStart, BreakEnd];

    public static SoundSet? Of(SoundStyle style) => style switch
    {
        SoundStyle.Off => null,
        SoundStyle.Drops => Drops,
        SoundStyle.Synthesizer => Synthesizer,
        _ => Electric,
    };

    /// <summary>Rises for the given time and falls for the whole length of the note.</summary>
    private static double Swell(double t, double length, double rise) =>
        Math.Pow(Math.Sin(Math.PI * Math.Min(0.5, Math.Min(t / rise, (length - t) / length))), 2);
}