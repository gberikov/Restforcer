using System.Runtime.InteropServices;
using Restforcer;

public class SoundsTests
{
    [Fact]
    public void Chimes_are_valid_quiet_at_both_ends_and_not_clipped()
    {
        foreach (var style in Enum.GetValues<SoundStyle>().Where(style => style != SoundStyle.Off))
        foreach (var moment in Enum.GetValues<SoundMoment>())
        {
            var chime = Sounds.Of(style, moment)!;
            var wave = chime.Wave();
            Assert.Equal(wave.Length - 8, BitConverter.ToInt32(wave, 4));
            Assert.Equal(wave.Length - 44, BitConverter.ToInt32(wave, 40));
            var samples = MemoryMarshal.Cast<byte, short>(wave.AsSpan(44)).ToArray();
            Assert.Equal(chime.Volume, samples.Max(s => Math.Abs((int)s)) / (double)short.MaxValue, 0.01);
            Assert.InRange(samples[0], -50, 50);
            Assert.InRange(samples[^1], -50, 50);
        }
    }

    [Theory]
    [InlineData(181, null)]
    [InlineData(180, SoundMoment.ThreeMinutes)]
    [InlineData(121, SoundMoment.ThreeMinutes)]
    [InlineData(120, SoundMoment.TwoMinutes)]
    [InlineData(60, SoundMoment.OneMinute)]
    [InlineData(1, SoundMoment.OneMinute)]
    [InlineData(0, null)]
    public void Every_minute_before_a_break_has_its_sound(int secondsLeft, SoundMoment? expected) =>
        Assert.Equal(expected, Sounds.Before(TimeSpan.FromSeconds(secondsLeft)));

    [Theory]
    [InlineData("""{ "SoundStyle": "Custom", "CustomSounds": null }""")]
    [InlineData("""{ "SoundStyle": "Custom", "CustomSounds": [{ "Style": "Drops" }] }""")]
    [InlineData("""{ "SoundStyle": "Custom", "CustomSounds": [null, null, null, null, null] }""")]
    [InlineData("""{ "SoundStyle": "Electric", "Sounds": true }""")]
    public void Broken_custom_sounds_are_replaced(string json)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, json);
            Assert.Equal(Sounds.DefaultCustom, State.Load(path).CustomSounds);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Custom_sounds_survive_a_restart()
    {
        var path = Path.GetTempFileName();
        try
        {
            var state = new State { SoundStyle = SoundStyle.Custom };
            state.CustomSounds[4] = new(SoundStyle.Electric, @"C:\Music\Звук.mp3");
            state.CustomSounds[0] = new(SoundStyle.Off);
            state.Save(path);
            var loaded = State.Load(path);
            Assert.Equal(SoundStyle.Custom, loaded.SoundStyle);
            Assert.Equal(state.CustomSounds, loaded.CustomSounds);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
