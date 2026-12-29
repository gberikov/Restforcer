using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Restforcer;

/// <summary>Finds apps and their icons through the Windows shell, so the icons are the ones the user knows.</summary>
public static class InstalledApps
{
    private const string AppsFolder = "shell:AppsFolder";
    private const int BiggerSizeOk = 1, IconOnly = 4;

    /// <summary>Everything in the Start menu: the app's ID and, for desktop apps, its exe.</summary>
    public static List<(string Id, string? Exe)> StartMenu()
    {
        var apps = new List<(string, string?)>();
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        foreach (var item in shell.NameSpace(AppsFolder).Items())
            apps.Add(((string)item.Path, item.ExtendedProperty("System.Link.TargetParsingPath") as string));
        return apps;
    }

    /// <summary>The path of a known app for <see cref="Icon"/>, or null if it isn't installed.</summary>
    public static string? Find(List<(string Id, string? Exe)> startMenu, KnownApp app)
    {
        foreach (var (id, exe) in startMenu)
        {
            if ((exe is not null && app.Processes.Contains(Path.GetFileNameWithoutExtension(exe), StringComparer.OrdinalIgnoreCase))
                || (app.IdPart is not null && id.Contains(app.IdPart, StringComparison.OrdinalIgnoreCase)))
                return $@"{AppsFolder}\{id}";
        }
        return null;
    }

    /// <summary>A path that stays the same when the app updates: folders of Store apps have the version in their names.</summary>
    public static string Lasting(List<(string Id, string? Exe)> startMenu, string exe)
    {
        // C:\Program Files\WindowsApps\<name>_<version>_<architecture>_<resources>_<publisher>\... has the ID <name>_<publisher>!<app>
        var folder = exe.Split('\\').SkipWhile(part => !part.Equals("WindowsApps", StringComparison.OrdinalIgnoreCase)).ElementAtOrDefault(1);
        if (folder?.Split('_') is not [var name, _, _, _, var publisher]) return exe;
        var id = startMenu.Find(app => app.Id.StartsWith($"{name}_{publisher}!", StringComparison.OrdinalIgnoreCase)).Id;
        return id is null ? exe : $@"{AppsFolder}\{id}";
    }

    /// <summary>Exe files of the open apps: first the ones that are recording now, then by name.</summary>
    public static List<string> Running()
    {
        var recording = Microphone.Users();
        var found = new List<(string Path, bool Recording)>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    var records = recording.Contains(process.ProcessName);
                    // Parts of Windows and of other apps, not something to choose
                    if (process.Id == Environment.ProcessId
                        || process.ProcessName is "explorer" or "ApplicationFrameHost" or "TextInputHost" or "msedgewebview2"
                        || (!records && process.MainWindowTitle.Length == 0)) continue;
                    // An app that updated while running may have no file any more
                    if (process.MainModule?.FileName is { } path && File.Exists(path)) found.Add((path, records));
                }
                catch (Exception e) when (e is Win32Exception or InvalidOperationException)
                {
                    // Runs as administrator or has just exited
                }
            }
        }
        return found.OrderByDescending(f => f.Recording).ThenBy(f => NameOf(f.Path)).Select(f => f.Path)
            .DistinctBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The name an exe gives itself, such as "Zoom Meetings".</summary>
    public static string NameOf(string exe)
    {
        var name = FileVersionInfo.GetVersionInfo(exe).FileDescription?.Trim();
        return string.IsNullOrEmpty(name) ? Path.GetFileNameWithoutExtension(exe) : name;
    }

    public static ImageSource? Icon(string? path, int size)
    {
        if (path is null) return null;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            SHCreateItemFromParsingName(path, 0, ref iid, out var factory);
            factory.GetImage(new Size32(size, size), BiggerSizeOk | IconOnly, out var bitmap);
            try
            {
                return Imaging.CreateBitmapSourceFromHBitmap(bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
            finally
            {
                DeleteObject(bitmap);
            }
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            // The app was removed or updated into another folder; the tile shows a plain icon
            return null;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(string path, nint context, ref Guid iid, out IShellItemImageFactory item);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint handle);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Size32(int Width, int Height);

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        void GetImage(Size32 size, int flags, out nint bitmap);
    }
}
