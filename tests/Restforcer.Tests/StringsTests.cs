using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Restforcer;

public class StringsTests
{
    private static readonly string[] Names = typeof(Strings)
        .GetProperties(BindingFlags.Public | BindingFlags.Static).Select(p => p.Name).Order().ToArray();

    /// <summary>English plus every language the build made a satellite assembly for.</summary>
    public static TheoryData<string> Languages()
    {
        var data = new TheoryData<string> { "" };
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "Restforcer.resources.dll", SearchOption.AllDirectories))
            data.Add(Path.GetFileName(Path.GetDirectoryName(file)!));
        return data;
    }

    [Fact]
    public void Russian_is_built() => Assert.Contains("ru", ((IEnumerable<object[]>)Languages()).Select(row => row[0]));

    [Theory]
    [MemberData(nameof(Languages))]
    public void Every_text_is_translated_with_the_same_placeholders(string language)
    {
        var set = Strings.Resources.GetResourceSet(new CultureInfo(language), true, tryParents: false)!;
        var texts = set.Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
        Assert.Equal(Names, texts.Keys.Order());
        foreach (var (name, text) in texts)
        {
            Assert.False(string.IsNullOrWhiteSpace(text), name);
            Assert.Equal(Placeholders(Strings.Resources.GetString(name, CultureInfo.InvariantCulture)!), Placeholders(text));
        }
    }

    private static string[] Placeholders(string text) =>
        Regex.Matches(text, @"\{.*?\}").Select(m => m.Value).Order().ToArray();
}
