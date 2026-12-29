using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace Restforcer;

/// <summary>
/// Interface texts. English is in Strings.resx and is the fallback; to add a language, translate a copy named
/// Strings.&lt;code&gt;.resx, add ideas/&lt;code&gt;.txt and add the code to <see cref="Languages"/>.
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

    /// <summary>The language of the texts, one of <see cref="Languages"/>.</summary>
    public static string CurrentCode()
    {
        var code = (_culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return Languages.Contains(code) ? code : "en";
    }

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
    public static string SettingsTitle => Get();
    public static string SectionBreaks => Get();
    public static string SectionCalls => Get();
    public static string SectionAppearance => Get();
    public static string Schedule => Get();
    public static string ScheduleItem => Get();
    public static string ScheduleShort => Get();
    public static string ScheduleHourly => Get();
    public static string ScheduleLong => Get();
    public static string WorkMinutes => Get();
    public static string BreakMinutes => Get();
    public static string ScheduleLegend => Get();
    public static string Recommended => Get();
    public static string WhenToBreak => Get();
    public static string IdleCounting => Get();
    public static string IdleHint => Get();
    public static string ClockCounting => Get();
    public static string ClockHint25 => Get();
    public static string ClockHint50 => Get();
    public static string ClockHint100 => Get();
    public static string CallsTitle => Get();
    public static string CallsAndClock => Get();
    public static string CallsPrivacy => Get();
    public static string CallApps => Get();
    public static string CallsHint => Get();
    public static string AddApp => Get();
    public static string OpenApps => Get();
    public static string ChooseProgram => Get();
    public static string Programs => Get();
    public static string Rename => Get();
    public static string Remove => Get();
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
