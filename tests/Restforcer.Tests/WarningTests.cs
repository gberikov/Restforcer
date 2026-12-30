using Restforcer;

public class WarningTests
{
    [Theory]
    [InlineData(WarningStyle.Countdown, 181, Warning.None)]
    [InlineData(WarningStyle.Countdown, 180, Warning.Countdown)]
    [InlineData(WarningStyle.Countdown, 1, Warning.Countdown)]
    [InlineData(WarningStyle.Countdown, 0, Warning.None)]
    [InlineData(WarningStyle.Card, 180, Warning.Card)]
    [InlineData(WarningStyle.Card, 173, Warning.Card)]
    [InlineData(WarningStyle.Card, 172, Warning.None)]
    [InlineData(WarningStyle.Card, 120, Warning.Card)]
    [InlineData(WarningStyle.Card, 60, Warning.Card)]
    [InlineData(WarningStyle.Card, 30, Warning.None)]
    [InlineData(WarningStyle.Glow, 61, Warning.None)]
    [InlineData(WarningStyle.Glow, 60, Warning.Glow)]
    [InlineData(WarningStyle.CardThenCountdown, 119, Warning.Card)]
    [InlineData(WarningStyle.CardThenCountdown, 61, Warning.None)]
    [InlineData(WarningStyle.CardThenCountdown, 60, Warning.Countdown)]
    public void Warns_in_the_chosen_way(WarningStyle style, int secondsLeft, Warning expected) =>
        Assert.Equal(expected, WarningWindow.At(style, TimeSpan.FromSeconds(secondsLeft)));
}
