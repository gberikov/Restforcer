using System.Text.Json;
using Restforcer;

public class CallAppsTests
{
    private static string? OnlyZoomAndChrome(KnownApp app) => app.Name is "Zoom" or "Chrome" ? app.Name : null;

    [Fact]
    public void All_known_apps_are_selected_by_default()
    {
        var tiles = CallApps.Tiles(new Settings(), app => app.Name);
        Assert.Equal(CallApps.Known.Select(a => a.Name), tiles.Select(t => t.Name));
        Assert.All(tiles, t => Assert.True(t.Selected));
    }

    [Fact]
    public void Unselecting_an_app_drops_all_its_processes_and_keeps_apps_that_are_not_installed()
    {
        var tiles = CallApps.Tiles(new Settings(), OnlyZoomAndChrome);
        Assert.Equal(["Zoom", "Chrome"], tiles.Select(t => t.Name));
        tiles[0].Selected = false;

        var saved = CallApps.Apply(new Settings(), tiles);
        Assert.DoesNotContain("Zoom", saved.CallApps);
        Assert.DoesNotContain("aomhost64", saved.CallApps);
        Assert.Contains("chrome", saved.CallApps);
        Assert.Contains("Discord", saved.CallApps);
        Assert.False(CallApps.Tiles(saved, OnlyZoomAndChrome)[0].Selected);
    }

    [Fact]
    public void Added_app_survives_saving_even_when_it_is_not_selected()
    {
        var tiles = CallApps.Tiles(new Settings(), OnlyZoomAndChrome);
        tiles.Add(new("Talk", ["talk64"], @"C:\talk64.exe", custom: true) { Selected = true });
        var saved = CallApps.Apply(new Settings(), tiles);
        Assert.Contains("talk64", saved.CallApps);

        saved = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(saved))!;
        tiles = CallApps.Tiles(saved, OnlyZoomAndChrome);
        Assert.True(tiles[^1].Selected);
        tiles[^1].Selected = false;
        tiles[^1].Name = "My talk";
        saved = CallApps.Apply(saved, tiles);
        Assert.DoesNotContain("talk64", saved.CallApps);
        Assert.Equal([new CustomApp("talk64", "My talk", @"C:\talk64.exe")], saved.CustomApps);

        tiles.RemoveAt(tiles.Count - 1);
        Assert.Empty(CallApps.Apply(saved, tiles).CustomApps);
    }

    [Fact]
    public void Store_app_is_remembered_without_its_version()
    {
        List<(string, string?)> startMenu = [("Other_abc!App", null), ("Talk_abc!App", null)];
        Assert.Equal(@"shell:AppsFolder\Talk_abc!App",
            InstalledApps.Lasting(startMenu, @"C:\Program Files\WindowsApps\Talk_1.2.0.0_x64__abc\talk64.exe"));
        Assert.Equal(@"C:\Talk\talk64.exe", InstalledApps.Lasting(startMenu, @"C:\Talk\talk64.exe"));
    }

    [Fact]
    public void Names_typed_into_the_old_list_become_apps()
    {
        var old = JsonSerializer.Deserialize<Settings>("""{"CallApps":["Zoom","talk64"]}""")!;
        var tiles = CallApps.Tiles(old, OnlyZoomAndChrome);
        Assert.Equal([("Zoom", true), ("Chrome", false), ("talk64", true)], tiles.Select(t => (t.Name, t.Selected)));
    }
}
