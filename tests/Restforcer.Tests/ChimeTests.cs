using System.Runtime.InteropServices;
using Restforcer;

public class ChimeTests
{
    [Fact]
    public void Chimes_are_valid_quiet_at_both_ends_and_not_clipped()
    {
        foreach (var chime in Enum.GetValues<SoundStyle>().SelectMany(style => SoundSet.Of(style)?.All ?? []))
        {
            var wave = chime.Wave();
            Assert.Equal(wave.Length - 8, BitConverter.ToInt32(wave, 4));
            Assert.Equal(wave.Length - 44, BitConverter.ToInt32(wave, 40));
            var samples = MemoryMarshal.Cast<byte, short>(wave.AsSpan(44)).ToArray();
            Assert.Equal(chime.Volume, samples.Max(s => Math.Abs((int)s)) / (double)short.MaxValue, 0.01);
            Assert.InRange(samples[0], -50, 50);
            Assert.InRange(samples[^1], -50, 50);
        }
    }
}
