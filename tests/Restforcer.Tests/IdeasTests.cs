using Restforcer;

public class IdeasTests
{
    [Fact]
    public void Every_line_of_the_lists_can_be_shown()
    {
        foreach (var language in Strings.Languages)
        {
            using var reader = new StreamReader(typeof(Ideas).Assembly.GetManifestResourceStream($"ideas.{language}.txt")!);
            var lines = reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
            Assert.Equal(lines, Ideas.BuiltIn(language));
        }
    }

    [Fact]
    public void Lines_that_cannot_be_shown_are_dropped()
    {
        var tooLong = new string('x', Ideas.MaxLength + 1);
        Assert.Equal(["Have tea", "Stretch"], Ideas.Parse($"Have tea\r\n\r\n  Stretch \n{tooLong}\nbad\0line\nHave tea\n"));
    }

    [Fact]
    public void Downloaded_list_wins_unless_it_is_empty()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Assert.Equal(Ideas.BuiltIn("ru"), Ideas.Load(folder, "ru"));
            File.WriteAllText(Path.Combine(folder, "ideas.ru.txt"), "Have tea\n");
            Assert.Equal(["Have tea"], Ideas.Load(folder, "ru"));
            File.WriteAllText(Path.Combine(folder, "ideas.ru.txt"), "\n");
            Assert.Equal(Ideas.BuiltIn("ru"), Ideas.Load(folder, "ru"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Ideas_do_not_repeat_in_a_break()
    {
        var ideas = Ideas.BuiltIn("en");
        var until = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var shown = Enumerable.Range(1, 20).Select(minute => BreakWindow.PickIdea(ideas, until, TimeSpan.FromMinutes(minute)));
        Assert.Equal(20, shown.Distinct().Count());
    }

    [Fact]
    public void Idea_stays_for_a_whole_minute()
    {
        var ideas = Ideas.BuiltIn("en");
        var until = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        string At(int minutes, int seconds) => BreakWindow.PickIdea(ideas, until, new TimeSpan(0, minutes, seconds));
        Assert.Equal(At(5, 0), At(4, 1));
        Assert.NotEqual(At(4, 1), At(4, 0));
        Assert.Equal(At(1, 0), At(0, 0));
    }
}
