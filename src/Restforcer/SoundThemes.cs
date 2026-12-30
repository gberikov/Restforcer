namespace Restforcer;

/// <summary>
/// The sounds of every theme, in the order of <see cref="SoundMoment"/>. The warnings get more uneasy, a break starts like a device
/// powering down and ends like one waking up. The end is the loudest, to be heard from another room.
/// </summary>
internal static class SoundThemes
{
    private const double G2 = 98, C3 = 130.81, G3 = 196, A3 = 220, C4 = 261.63, D4 = 293.66, Eb4 = 311.13, E4 = 329.63, F4 = 349.23,
        G4 = 392, C5 = 523.25;

    private static readonly Echo Short = new(0.13, 0.3), Long = new(0.19, 0.3);

    /// <summary>Electric chirps (notes that slide to another pitch), then soft waves (notes that hold theirs).</summary>
    private static readonly Timbre Electricity = new(progress => progress, (t, length, angle, slides) =>
        Swell(t, length, Math.Min(0.24, length * 0.5)) * (slides
            ? 0.7 * (1 + 0.3 * Math.Sin(2 * Math.PI * 60 * t)) * Math.Sin(angle + 0.3 * Math.Sin(angle))
            : 0.5 * (Math.Sin(angle) + Math.Sin(1.004 * angle)) + 0.1 * Math.Sin(2 * angle)));

    /// <summary>Every note bends quickly to another pitch and dies away.</summary>
    private static readonly Timbre Water = new(progress => Math.Min(1, 2 * progress), (t, length, angle, _) =>
        Math.Min(1, t / 0.015) * Math.Pow(1 - t / length, 2) * (Math.Sin(angle) + 0.12 * Math.Sin(2 * angle)));

    private static readonly Timbre Synth = new(progress => progress, (t, length, angle, _) =>
        Swell(t, length, 0.05) * Math.Sin(angle + 0.35 * Math.Exp(-6 * t) * Math.Sin(angle)));

    // Instruments: a few overtones, each with a decay of its own
    private static readonly Timbre GlassKey = Instrument(0.35, (age, angle) =>
        (0.46 * Math.Exp(-10 * Math.Max(0, age - 0.06)) + 0.05 * Math.Exp(-1.2 * age)) * Math.Sin(angle) + 0.15 * Math.Exp(-17 * age) * Math.Sin(2 * angle));

    private static readonly Timbre Wave = Instrument(0.35, (age, angle) =>
        Math.Min(1, age / 0.013) / (1 + Math.Pow(age / 0.95, 9)) * (0.5 * Math.Sin(angle) + 0.4 * Math.Sin(2 * angle)));

    private static readonly Timbre Mallet = Instrument(0.3, (age, angle) =>
        Math.Exp(-5.6 * age) * Math.Sin(angle) + 0.4 * Math.Exp(-24 * age) * Math.Sin(4 * angle));

    private static readonly Timbre Piano = Instrument(0.3, (age, angle) =>
        Math.Min(1, age / 0.01) * (Math.Exp(-0.9 * age) * Math.Sin(angle) + 0.67 * Math.Exp(-1.5 * age) * Math.Sin(2 * angle)
            + 0.06 * Math.Exp(-1.8 * age) * Math.Sin(3 * angle) + 0.05 * Math.Exp(-2.7 * age) * Math.Sin(4 * angle)));

    private static readonly Timbre Tine = Instrument(0.3, (age, angle) =>
        Math.Exp(-1.6 * age) * Math.Sin(angle) + 0.01 * Math.Exp(-10 * age) * Math.Sin(4.2 * angle));

    /// <summary>Flutters, which only the longer notes show.</summary>
    private static readonly Timbre Beep = Instrument(0.3, (age, angle) =>
        Math.Min(1, age / 0.06) * (0.8 + 0.2 * Math.Cos(2 * Math.PI * 5 * age)) / (1 + Math.Pow(age / 0.67, 12)) * Math.Sin(angle));

    private static readonly Chime[] Glass =
    [
        new(0.25, Short, [Key(0, 0), Key(0.2, 7), Low(0.12, 1.2)]),
        new(0.3, Short, [Key(0, 0), Key(0.18, 7), Key(0.5, 0), Key(0.68, 8), Low(0.14, 1.6)]),
        new(0.35, Short, [Key(0, 0), Key(0.14, 7), Key(0.36, 0), Key(0.5, 8), Key(0.72, 0), Key(0.86, 9), Low(0.18, 1.8, -11)]),
        new(0.38, Short, [Key(0, 7), Key(0.24, 0), Key(0.5, -5), Note(Wave, 0.5, -5, 1.7, 0.5, -19)]),
        new(0.85, Short,
        [
            Key(0, 0), Key(0.16, 7), Key(0.32, 12, 1.6),
            Note(Wave, 0.2, -12, 1.9, 0.35), Note(Wave, 0.32, 0, 1.9, 0.35), Note(Wave, 0.32, 4, 1.9, 0.3), Note(Wave, 0.32, 7, 1.9, 0.3),
        ]),
    ];

    /// <summary>Three notes up: a major chord, a minor one, then a diminished one that climbs.</summary>
    private static readonly Chime[] Marimba =
    [
        new(0.25, Short, Run(Mallet, 0, 0.16, 0, 4, 7)),
        new(0.3, Short, [.. Run(Mallet, 0, 0.14, 0, 3, 7), .. Run(Mallet, 0.56, 0.14, 0, 3, 7)]),
        new(0.35, Short, [.. Run(Mallet, 0, 0.11, 0, 3, 6), .. Run(Mallet, 0.42, 0.11, 1, 4, 7), .. Run(Mallet, 0.84, 0.11, 2, 5, 8)]),
        new(0.38, Short, [.. Run(Mallet, 0, 0.2, 7, 3, 0), Note(Mallet, 0.66, -5), Note(Mallet, 0.95, -12, 1.4, 1.2, -17)]),
        new(0.85, Short, [.. Run(Mallet, 0, 0.12, 0, 4, 7, 12), .. Chord(Mallet, 0.6, 0.03, 1.6, 0, 7, 12, 16)]),
    ];

    /// <summary>Soft chords that lose their calm.</summary>
    private static readonly Chime[] ElectricPiano =
    [
        new(0.25, Short, Chord(Piano, 0, 0.05, 1.6, 0, 4, 7, 11)),
        new(0.3, Short, [.. Chord(Piano, 0, 0.04, 0.8, 0, 3, 7, 10), .. Chord(Piano, 0.5, 0.04, 1.6, 0, 3, 7, 10)]),
        new(0.35, Short,
            [.. Chord(Piano, 0, 0.02, 0.5, 0, 3, 6, 9), .. Chord(Piano, 0.33, 0.02, 0.5, 0, 3, 6, 9), .. Chord(Piano, 0.66, 0.02, 1.3, 1, 4, 7, 10)]),
        new(0.38, Short,
        [
            .. Chord(Piano, 0, 0.05, 1, -5, 0, 3, 7),
            Note(Piano, 0.6, -12, 1.8, 0.7, -19), Note(Piano, 0.66, -5, 1.8, 0.7, -12), Note(Piano, 0.72, 0, 1.8, 0.7, -7), Note(Piano, 0.78, 3, 1.8, 0.7, -4),
        ]),
        new(0.85, Short, [.. Chord(Piano, 0, 0.06, 1.2, -12, -5, 0, 4), .. Chord(Piano, 0.5, 0.06, 2.2, -12, 0, 4, 7, 11, 14)]),
    ];

    /// <summary>Two notes down, like a cuckoo.</summary>
    private static readonly Chime[] Kalimba =
    [
        new(0.25, Short, [Note(Tine, 0, 9), Note(Tine, 0.26, 4)]),
        new(0.3, Short, [Note(Tine, 0, 9), Note(Tine, 0.2, 4), Note(Tine, 0.55, 9), Note(Tine, 0.75, 3)]),
        new(0.35, Short,
            [Note(Tine, 0, 9), Note(Tine, 0.14, 3), Note(Tine, 0.36, 10), Note(Tine, 0.5, 4), Note(Tine, 0.72, 11, 1, 1.1), Note(Tine, 0.86, 5, 1, 1.1)]),
        new(0.38, Short,
        [
            Note(Tine, 0, 12), Note(Tine, 0.13, 9), Note(Tine, 0.28, 7), Note(Tine, 0.46, 4), Note(Tine, 0.68, 2), Note(Tine, 0.95, 0),
            Note(Tine, 1.3, -5, 1.3, 1.1),
        ]),
        new(0.85, Short, [.. Run(Tine, 0, 0.09, 0, 2, 4, 7, 9, 12), .. Chord(Tine, 0.7, 0, 1, 0, 7, 16)]),
    ];

    /// <summary>One, two, then twice three pulses of a console.</summary>
    private static readonly Chime[] Spaceship =
    [
        new(0.25, Short, [Note(Beep, 0, 7, 0.16)]),
        new(0.3, Short, [Note(Beep, 0, 7, 0.13), Note(Beep, 0.2, 7, 0.13)]),
        new(0.35, Short,
        [
            Note(Beep, 0, 7, 0.1), Note(Beep, 0.14, 7, 0.1), Note(Beep, 0.28, 7, 0.1),
            Note(Beep, 0.6, 8, 0.1, 1.1), Note(Beep, 0.74, 8, 0.1, 1.1), Note(Beep, 0.88, 8, 0.16, 1.1),
        ]),
        new(0.38, Short, [Note(Beep, 0, 7, 0.12), Note(Beep, 0.16, 3, 0.12), Note(Beep, 0.34, 0, 0.9, 1, -17)]),
        new(0.85, Short, [Note(Beep, 0, -12, 0.55, 0.8, 3), Note(Beep, 0.6, 7, 0.12), Note(Beep, 0.76, 12, 0.35)]),
    ];

    private static readonly Chime[] Electric =
    [
        new(0.22, Short, Notes(Electricity, (0, 0.14, 196, 392), (0.08, 0.7, 294, 294), (0.08, 0.7, 392, 392))),
        new(0.27, Short, Notes(Electricity, (0, 0.13, 220, 440), (0.18, 0.13, 220, 440), (0.26, 0.7, 294, 294), (0.26, 0.7, 349, 349))),
        new(0.32, Short, Notes(Electricity,
            (0, 0.13, 240, 520), (0.17, 0.13, 240, 520), (0.34, 0.13, 260, 620), (0.42, 0.7, 311, 311), (0.42, 0.7, 440, 440))),
        new(0.38, Short, Notes(Electricity, (0, 0.5, 392, 392), (0, 0.5, 262, 262), (0.35, 0.16, 520, 240), (0.45, 1.2, 262, 87), (0.45, 0.9, 131, 87))),
        new(0.8, Short, Notes(Electricity,
            (0, 0.22, 160, 640), (0.14, 1.2, 262, 262), (0.14, 1.2, 392, 392), (0.32, 1.8, C5, C5), (0.32, 1.8, 330, 330))),
    ];

    private static readonly Chime[] Drops =
    [
        new(0.22, Long, Notes(Water, (0, 0.3, 220, 262), (0.22, 0.45, 294, 349))),
        new(0.27, Long, Notes(Water, (0, 0.3, 270, 330), (0.2, 0.3, 270, 330), (0.4, 0.45, 330, 392))),
        new(0.32, Long, Notes(Water, (0, 0.3, 300, 360), (0.16, 0.3, 360, 430), (0.32, 0.3, 300, 360), (0.48, 0.45, 360, 510))),
        new(0.38, Long, Notes(Water, (0, 0.35, 392, 330), (0.22, 0.35, 330, 262), (0.44, 0.35, 262, 196), (0.7, 0.9, 196, 98))),
        new(0.8, Long, Notes(Water,
            (0, 0.3, 175, 220), (0.16, 0.3, 220, 262), (0.32, 0.3, 262, 330), (0.48, 0.3, 330, 392), (0.7, 1.6, 494, C5), (0.7, 1.6, 330, 330))),
    ];

    private static readonly Chime[] Synthesizer =
    [
        new(0.2, Short, Notes(Synth, (0, 0.16, G3, G3), (0.18, 0.35, D4, D4))),
        new(0.25, Short, Notes(Synth, (0, 0.14, D4, D4), (0.17, 0.14, D4, D4), (0.34, 0.3, F4, F4))),
        new(0.3, Short, Notes(Synth, (0, 0.14, A3, A3), (0.15, 0.14, Eb4, Eb4), (0.3, 0.14, A3, A3), (0.45, 0.3, Eb4, Eb4))),
        new(0.35, Short, Notes(Synth, (0, 0.16, G4, G4), (0.15, 0.16, Eb4, Eb4), (0.3, 1.1, C4, G2))),
        new(0.8, Short, Notes(Synth, (0, 0.8, C3, C4), (0.72, 0.16, E4, E4), (0.87, 0.16, G4, G4), (1.02, 1.2, C5, C5), (1.02, 1.2, G4, G4))),
    ];

    /// <summary>Null when there is nothing to play.</summary>
    public static Chime[]? Of(SoundStyle style) => style switch
    {
        SoundStyle.Off => null,
        SoundStyle.Marimba => Marimba,
        SoundStyle.ElectricPiano => ElectricPiano,
        SoundStyle.Kalimba => Kalimba,
        SoundStyle.Spaceship => Spaceship,
        SoundStyle.Electric => Electric,
        SoundStyle.Drops => Drops,
        SoundStyle.Synthesizer => Synthesizer,
        _ => Glass,
    };

    /// <summary>Rises for the given time and falls for the whole length of the note.</summary>
    private static double Swell(double t, double length, double rise) =>
        Math.Pow(Math.Sin(Math.PI * Math.Min(0.5, Math.Min(t / rise, (length - t) / length))), 2);

    /// <summary>
    /// Fades out over the given part of the note. The age is in seconds at middle C, and runs faster in higher notes: they die away
    /// sooner, as the strings and bars of real instruments do.
    /// </summary>
    private static Timbre Instrument(double fade, Func<double, double, double> voice) => new(progress => progress * progress, (t, length, angle, _) =>
        Math.Min(1, t / 0.004) * Math.Min(1, (1 - t / length) / fade) * voice(angle / (2 * Math.PI * C4), angle));

    private static Note[] Notes(Timbre timbre, params (double At, double Length, double From, double To)[] notes) =>
        [.. notes.Select(n => new Note(timbre, n.At, n.Length, n.From, n.To))];

    // The rest count pitch in semitones from middle C
    private static Note Note(Timbre timbre, double at, double pitch, double length = 1, double gain = 1, double? to = null) =>
        new(timbre, at, length, Hertz(pitch), Hertz(to ?? pitch), gain);

    private static Note[] Run(Timbre timbre, double at, double step, params double[] pitches) =>
        [.. pitches.Select((pitch, i) => Note(timbre, at + i * step, pitch))];

    private static Note[] Chord(Timbre timbre, double at, double strum, double length, params double[] pitches) =>
        [.. pitches.Select((pitch, i) => Note(timbre, at + i * strum, pitch, length, 0.7))];

    private static Note Key(double at, double pitch, double length = 0.9) => Note(GlassKey, at, pitch, length);

    private static Note Low(double gain, double length, double to = -12) => Note(Wave, 0.05, -12, length, gain, to);

    private static double Hertz(double semitones) => C4 * Math.Pow(2, semitones / 12);
}
