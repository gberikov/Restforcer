using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Markup;

namespace Restforcer;

/// <summary>
/// Interface texts. English is in Strings.resx and is the fallback; to add a language, translate a copy named
/// Strings.&lt;code&gt;.resx, add ideas/&lt;code&gt;.txt and add the code to <see cref="Languages"/>.
/// </summary>
public static class Strings
{
    public static readonly ResourceManager Resources = new("Restforcer.Strings", typeof(Strings).Assembly);

    // In the order of the list in the settings: by the language's own name, scripts one after another
    public static readonly string[] Languages =
    [
        "de", "en", "es", "fr", "id", "it", "nl", "pl", "pt", "vi", "tr",
        "ru", "uk", "kk", "ar", "hi", "ja", "ko", "zh-Hans", "zh-Hant",
    ];

    // Not CurrentUICulture: WPF restores that after each event handler
    private static CultureInfo? _culture;

    /// <summary>Switches the language; null or an unknown code means the Windows display language.</summary>
    public static void Use(string? language) =>
        _culture = Languages.Contains(language) ? new CultureInfo(language!) : null;

    /// <summary>The language of the texts, one of <see cref="Languages"/>.</summary>
    public static string CurrentCode()
    {
        // From zh-TW to zh-Hant, from pt-BR to pt
        for (var culture = _culture ?? CultureInfo.CurrentUICulture; culture.Name.Length > 0; culture = culture.Parent)
            if (Languages.Contains(culture.Name)) return culture.Name;
        return "en";
    }

    /// <summary>Sets the writing direction, and the language, which decides how Chinese characters look.</summary>
    public static void ApplyTo(FrameworkElement element)
    {
        var culture = new CultureInfo(CurrentCode());
        element.Language = XmlLanguage.GetLanguage(culture.Name);
        element.FlowDirection = culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    public static string BreakSoonTitle => Get();
    public static string BreakSoonText => Get();
    public static string UpdateReadyTitle => Get();
    public static string UpdateReadyText => Get();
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
    public static string CallsAndIdle => Get();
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
    public static string WarningTitle => Get();
    public static string WarningCountdown => Get();
    public static string WarningCountdownHint => Get();
    public static string WarningCard => Get();
    public static string WarningCardHint => Get();
    public static string WarningGlow => Get();
    public static string WarningGlowHint => Get();
    public static string WarningCardThenCountdown => Get();
    public static string WarningCardThenCountdownHint => Get();
    public static string SectionSounds => Get();
    public static string SoundTheme => Get();
    public static string SoundCustom => Get();
    public static string SoundBefore => Get();
    public static string SoundStart => Get();
    public static string SoundEnd => Get();
    public static string ChooseFile => Get();
    public static string AudioFiles => Get();
    public static string SoundCustomHint => Get();
    public static string SoundGlass => Get();
    public static string SoundMarimba => Get();
    public static string SoundElectricPiano => Get();
    public static string SoundKalimba => Get();
    public static string SoundSpaceship => Get();
    public static string SoundElectric => Get();
    public static string SoundDrops => Get();
    public static string SoundSynthesizer => Get();
    public static string SoundOff => Get();
    public static string Listen => Get();
    public static string StopListening => Get();
    public static string Cancel => Get();
    public static string Save => Get();

    /// <summary>The text without its access key, "_Save" or "保存(_S)", for screen readers.</summary>
    public static string Spoken(string text) => Regex.Replace(text, @"\u200F?\(_.\)|_", "");

    private static string Get([CallerMemberName] string name = "") => Resources.GetString(name, _culture)!;
}
