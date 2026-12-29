using System.IO;
using System.Net.Http;

namespace Restforcer;

/// <summary>
/// What to do during a break. The lists are in the ideas folder of the repository: the app downloads them from there
/// once a day, and a copy from build time is the fallback.
/// </summary>
public static class Ideas
{
    /// <summary>Longer lines don't fit the break screen.</summary>
    public const int MaxLength = 45;

    // Installed copies read this address, so the files must stay there
    private const string Source = "https://raw.githubusercontent.com/gberikov/Restforcer/master/ideas/";

    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(1);

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 256 * 1024,
    };

    public static string[] Load(string folder, string language)
    {
        try
        {
            var downloaded = Parse(File.ReadAllText(PathOf(folder, language)));
            if (downloaded.Length > 0) return downloaded;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not downloaded yet
        }
        return BuiltIn(language);
    }

    public static string[] BuiltIn(string language)
    {
        using var reader = new StreamReader(typeof(Ideas).Assembly.GetManifestResourceStream($"ideas.{language}.txt")!);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Downloads the list if the saved one is older than a day. On failure the saved one stays.</summary>
    public static async Task RefreshAsync(string folder, string language)
    {
        try
        {
            var path = PathOf(folder, language);
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < MaxAge) return;
            var ideas = Parse(await Http.GetStringAsync($"{Source}{language}.txt"));
            if (ideas.Length == 0) return;
            Directory.CreateDirectory(folder);
            File.WriteAllLines(path + ".tmp", ideas);
            File.Move(path + ".tmp", path, overwrite: true);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            // Offline; the next try is in an hour
        }
    }

    /// <summary>One idea per line. Drops what can't be shown, because nobody can close the break screen.</summary>
    public static string[] Parse(string text) => text
        .Split('\n', StringSplitOptions.TrimEntries)
        .Where(line => line.Length is > 0 and <= MaxLength && !line.Any(char.IsControl))
        .Distinct()
        .ToArray();

    private static string PathOf(string folder, string language) => Path.Combine(folder, $"ideas.{language}.txt");
}
