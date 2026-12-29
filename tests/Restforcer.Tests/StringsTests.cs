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
    public void Ideas_fit_the_screen_and_do_not_repeat_in_a_break()
    {
        foreach (var language in Strings.Languages)
        {
            Strings.Use(language);
            var ideas = Strings.Ideas.Split('\n', StringSplitOptions.TrimEntries);
            Strings.Use(null);
            Assert.All(ideas, idea => Assert.InRange(idea.Length, 1, 45));
            Assert.Equal(ideas.Length, ideas.Distinct().Count());

            var until = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
            var shown = Enumerable.Range(0, 20)
                .Select(minute => BreakWindow.PickIdea([.. ideas], until, TimeSpan.FromMinutes(minute)));
            Assert.Equal(20, shown.Distinct().Count());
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
            Assert.NotEqual("Save", russian);
            Strings.Use("en");
            Assert.Equal("Save", Strings.Save);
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
