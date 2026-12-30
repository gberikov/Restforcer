using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Restforcer;

public class StringsTests
{
    private static readonly string[] Names = typeof(Strings)
        .GetProperties(BindingFlags.Public | BindingFlags.Static).Select(p => p.Name).Order().ToArray();

    [Fact]
    public void Every_built_language_can_be_chosen()
    {
        var translated = Directory
            .GetFiles(AppContext.BaseDirectory, "Restforcer.resources.dll", SearchOption.AllDirectories)
            .Select(file => Path.GetFileName(Path.GetDirectoryName(file)!));
        Assert.Equal(Strings.Languages.Order(), translated.Append("en").Order());
    }

    [Fact]
    public void Every_text_is_translated_with_the_same_placeholders()
    {
        foreach (var language in Strings.Languages)
        {
            var culture = language == "en" ? CultureInfo.InvariantCulture : new CultureInfo(language);
            var set = Strings.Resources.GetResourceSet(culture, true, tryParents: false)!;
            var texts = set.Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
            Assert.Equal(Names, texts.Keys.Order());
            foreach (var (name, text) in texts)
            {
                Assert.False(string.IsNullOrWhiteSpace(text), $"{language}: {name}");
                Assert.Equal(Placeholders(Strings.Resources.GetString(name, CultureInfo.InvariantCulture)!), Placeholders(text));
            }
        }
    }

    [Fact]
    public void Access_keys_do_not_repeat_on_a_settings_page()
    {
        string[] everywhere = ["SectionBreaks", "SectionCalls", "SectionAppearance", "SectionSounds", "Cancel", "Save"];
        string[][] pages =
        [
            ["ScheduleShort", "ScheduleHourly", "ScheduleLong", "IdleCounting", "ClockCounting"],
            ["AddApp"],
            ["Language", "OledFriendly", "WarningTitle"],
            ["SoundTheme"],
        ];
        string[][] menus = [["OpenSettings", "QuitAfterBreak"], ["Rename", "Remove"]];
        foreach (var language in Strings.Languages)
        {
            foreach (var page in pages.Select(p => (string[])[.. everywhere, .. p]).Concat(menus))
            {
                var keys = page
                    .Select(name => Regex.Match(Strings.Resources.GetString(name, new CultureInfo(language))!, "_(.)").Groups[1].Value.ToUpperInvariant())
                    .ToArray();
                Assert.DoesNotContain("", keys);
                // Letters with marks, such as Ź or Ủ, have no key of their own on most keyboards
                Assert.All(keys, key => Assert.Matches("^[A-ZА-Я]$", key));
                Assert.Equal(keys.Length, keys.Distinct().Count());
            }
        }
    }

    [Theory]
    [InlineData("Re_name", "Rename")]
    [InlineData("保存(_S)", "保存")]
    [InlineData("設定(_S)…", "設定…")]
    [InlineData("Zoom (work)", "Zoom (work)")]
    public void Access_keys_are_not_read_aloud(string text, string spoken) => Assert.Equal(spoken, Strings.Spoken(text));

    [Theory]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("pt-BR", "pt")]
    [InlineData("sv-SE", "en")]
    public void Language_of_windows_is_found(string windows, string expected)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(windows);
            Assert.Equal(expected, Strings.CurrentCode());
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    public void Chosen_language_wins_over_windows()
    {
        var windows = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ru");
            var russian = Strings.Save;
            Assert.NotEqual("_Save", russian);
            Strings.Use("en");
            Assert.Equal("_Save", Strings.Save);
            Strings.Use("no such language");
            Assert.Equal(russian, Strings.Save);
        }
        finally
        {
            Strings.Use(null);
            CultureInfo.CurrentUICulture = windows;
        }
    }

    private static string[] Placeholders(string text) =>
        Regex.Matches(text, @"\{.*?\}").Select(m => m.Value).Order().ToArray();
}
