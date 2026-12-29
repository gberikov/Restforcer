using System.ComponentModel;
using System.IO;
using System.Windows.Media;

namespace Restforcer;

/// <summary>An app the user added to the call apps.</summary>
/// <param name="Process">Process name without .exe.</param>
/// <param name="Path">Where the icon comes from.</param>
public sealed record CustomApp(string Process, string Name, string? Path);

/// <param name="IdPart">A part of the app's ID in the Start menu, for apps whose shortcut doesn't lead to their exe.</param>
public sealed record KnownApp(string Name, string[] Processes, string? IdPart = null);

/// <summary>A call app in the settings window.</summary>
public sealed class CallTile(string name, string[] processes, string? path, bool custom) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string[] Processes => processes;
    public string? Path => path;
    public bool Custom => custom;
    public ImageSource? Icon { get; set; }

    public string Name
    {
        get => name;
        set
        {
            name = value;
            PropertyChanged?.Invoke(this, new(nameof(Name)));
        }
    }

    public bool Selected
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Selected)));
        }
    }

    public bool Renaming
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Renaming)));
        }
    }
}

public static class CallApps
{
    public static readonly KnownApp[] Known =
    [
        new("Zoom", ["Zoom", "aomhost64"], "zoom.us"), // aomhost64 is Zoom's audio host
        new("Teams", ["Teams", "ms-teams", "ms-teams_modulehost"], "Teams"),
        new("Telegram", ["Telegram"], "TelegramDesktop"),
        new("WhatsApp", ["WhatsApp", "WhatsApp.Root"], "WhatsAppDesktop"),
        new("Discord", ["Discord"], "Discord"),
        new("Slack", ["Slack"], "Slack"),
        new("Signal", ["Signal"]),
        new("Viber", ["Viber"]),
        new("Webex", ["CiscoCollabHost", "atmgr"]), // atmgr runs meetings on the older platform
        new("MAX", ["max"]),
        new("VK Calls", ["vkcalls"]),
        new("VK Teams", ["vkteams"]),
        new("Yandex Telemost", ["YandexTelemost"]),
        new("Kontur.Talk", ["ktalk", "Толк"]),
        new("TrueConf", ["TrueConf"]),
        new("BiP", ["BiP"]),
        new("LINE", ["LINE", "LineLauncher", "LineCall"]),
        new("KakaoTalk", ["KakaoTalk"]),
        new("Zalo", ["Zalo", "ZaloCall"]),
        new("WeChat", ["Weixin", "WeChat"]), // WeChat before version 4
        new("WeCom", ["WXWork"]),
        new("QQ", ["QQ"]),
        new("Tencent Meeting", ["wemeetapp"]),
        new("VooV Meeting", ["voovmeetingapp"]),
        new("DingTalk", ["DingTalk", "DingtalkLauncher", "DingTalklite"]),
        new("Feishu", ["Feishu"]),
        new("Lark", ["Lark"]),
        new("Chrome", ["chrome"]),
        new("Edge", ["msedge"]),
        new("Firefox", ["firefox"]),
        new("Brave", ["brave"]),
        new("Opera", ["opera"], "Opera"),
        new("Yandex Browser", ["browser"]),
    ];

    /// <summary>The known apps of the versions that did not save <see cref="Settings.OfferedApps"/>.</summary>
    private static readonly string[] FirstKnown =
        ["Zoom", "Teams", "Telegram", "WhatsApp", "Discord", "Slack", "Chrome", "Edge", "Firefox", "Brave", "Opera", "Yandex Browser"];

    /// <summary>Selects the known apps that an update has brought, except the ones the user had added by hand.</summary>
    public static Settings SelectNew(Settings settings) => settings with
    {
        CallApps = Known.Where(a => !(settings.OfferedApps ?? FirstKnown).Contains(a.Name)
                && !settings.CustomApps.Any(c => a.Processes.Contains(c.Process, StringComparer.OrdinalIgnoreCase)))
            .SelectMany(a => a.Processes)
            .Union(settings.CallApps, StringComparer.OrdinalIgnoreCase)
            .ToArray(),
        OfferedApps = Known.Select(a => a.Name).ToArray(),
    };

    /// <summary>Known apps that are installed, then the ones the user added.</summary>
    /// <param name="find">Where the shell can find a known app, or null if it isn't installed.</param>
    public static List<CallTile> Tiles(Settings settings, Func<KnownApp, string?> find)
    {
        var tiles = new List<CallTile>();
        foreach (var app in Known)
            if (find(app) is { } path)
                tiles.Add(new(app.Name, app.Processes, path, custom: false));
        // A known app added by hand may have got its shortcut in the Start menu since then
        foreach (var app in settings.CustomApps.Where(a => !Has(tiles, a.Process)).ToArray())
            tiles.Add(new(app.Name, [app.Process], app.Path, custom: true));
        // Typed into the plain list that older versions had
        foreach (var process in settings.CallApps.Where(p => !IsKnown(p) && !Has(tiles, p)).ToArray())
            tiles.Add(new(process, [process], null, custom: true));

        foreach (var tile in tiles)
            tile.Selected = tile.Processes.Any(p => settings.CallApps.Contains(p, StringComparer.OrdinalIgnoreCase));
        return tiles;
    }

    /// <summary>
    /// Puts the choice into the settings. Known apps without a tile stay as they were, ready to be installed,
    /// unless the user had added them by hand and has now removed the tile.
    /// </summary>
    public static Settings Apply(Settings settings, IReadOnlyCollection<CallTile> tiles) => settings with
    {
        CallApps = tiles.Where(t => t.Selected).SelectMany(t => t.Processes)
            .Concat(settings.CallApps.Where(p => IsKnown(p) && !Has(tiles, p)
                && !settings.CustomApps.Any(a => a.Process.Equals(p, StringComparison.OrdinalIgnoreCase))))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray(),
        CustomApps = tiles.Where(t => t.Custom).Select(t => new CustomApp(t.Processes[0], t.Name, t.Path)).ToArray(),
        OfferedApps = Known.Select(a => a.Name).ToArray(),
    };

    public static bool Has(IEnumerable<CallTile> tiles, string process) =>
        tiles.Any(t => t.Processes.Contains(process, StringComparer.OrdinalIgnoreCase));

    private static bool IsKnown(string process) =>
        Known.Any(a => a.Processes.Contains(process, StringComparer.OrdinalIgnoreCase));
}
