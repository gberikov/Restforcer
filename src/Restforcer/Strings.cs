using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace Restforcer;

/// <summary>
/// Interface texts. English is in Strings.resx and is the fallback; to add a language, translate a copy named
/// Strings.&lt;code&gt;.resx and add the code to <see cref="Languages"/>.
/// </summary>
public static class Strings
{
    public static readonly ResourceManager Resources = new("Restforcer.Strings", typeof(Strings).Assembly);

    public static readonly string[] Languages = ["en", "ru"];

    // Not CurrentUICulture: WPF restores that after each event handler
    private static CultureInfo? _culture;

    /// <summary>Switches the language; null or an unknown code means the Windows display language.</summary>
    public static void Use(string? language) =>
        _culture = Languages.Contains(language) ? new CultureInfo(language!) : null;

    public static string BreakSoonTitle => Get();
    public static string BreakSoonText => Get();
    public static string QuitAfterBreak => Get();
    public static string OpenSettings => Get();
    public static string StatusOnBreak => Get();
    public static string StatusWaitingForCall => Get();
    public static string StatusNextBreak => Get();
    public static string Minutes => Get();
    public static string Seconds => Get();
    public static string BreakWindowTitle => Get();
    public static string Until => Get();
    /// <summary>What to do during a break, one idea per line.</summary>
    public static string Ideas => Get();
    public static string SettingsTitle => Get();
    public static string SectionBreaks => Get();
    public static string SectionCalls => Get();
    public static string SectionAppearance => Get();
    public static string Schedule => Get();
    public static string ScheduleItem => Get();
    public static string WhenToBreak => Get();
    public static string IdleCounting => Get();
    public static string IdleHint => Get();
    public static string ClockCounting => Get();
    public static string ClockHint25 => Get();
    public static string ClockHint50 => Get();
    public static string ClockHint100 => Get();
    public static string CallApps => Get();
    public static string CallsHint => Get();
    public static string MicrophoneUsed => Get();
    public static string MicrophoneFree => Get();
    public static string AppliesAfterBreak => Get();
    public static string AppliesAtOnce => Get();
    public static string Language => Get();
    public static string LanguageOfWindows => Get();
    public static string OledFriendly => Get();
    public static string OledHint => Get();
    public static string Cancel => Get();
    public static string Save => Get();

    private static string Get([CallerMemberName] string name = "") => Resources.GetString(name, _culture)!;
}
