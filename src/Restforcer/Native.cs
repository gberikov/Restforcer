using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace Restforcer;

internal static class Native
{
    /// <summary>Time since the last keyboard or mouse input.</summary>
    public static TimeSpan IdleTime()
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return TimeSpan.Zero;
        // Both are 32-bit tick counts that wrap every 49.7 days, so subtract unchecked
        return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time));
    }

    /// <summary>
    /// When the user signed in. Used instead of boot time, which "Fast startup" keeps across a shutdown.
    /// </summary>
    public static DateTimeOffset SessionStart()
    {
        const int currentSession = -1, sessionInfo = 24;
        if (!WTSQuerySessionInformation(0, currentSession, sessionInfo, out var buffer, out _))
            throw new Win32Exception();
        try
        {
            return DateTimeOffset.FromFileTime(Marshal.PtrToStructure<WtsInfo>(buffer).LogonTime);
        }
        finally
        {
            WTSFreeMemory(buffer);
        }
    }

    /// <summary>
    /// What a key types in each installed keyboard layout, the current one first. Then the Latin letter of the key,
    /// for people who have only an Arabic or Hindi layout.
    /// </summary>
    public static IEnumerable<string> Letters(int virtualKey)
    {
        var layouts = new nint[GetKeyboardLayoutList(0, null)];
        GetKeyboardLayoutList(layouts.Length, layouts);
        const uint keepKeyboardState = 4;
        foreach (var layout in layouts.Prepend(GetKeyboardLayout(0)).Distinct())
        {
            var typed = new char[8];
            if (ToUnicodeEx((uint)virtualKey, 0, new byte[256], typed, typed.Length, keepKeyboardState, layout) == 1)
                yield return typed[0].ToString();
        }
        if (virtualKey is >= 'A' and <= 'Z') yield return ((char)virtualKey).ToString();
    }

    public static bool ShuttingDown => GetSystemMetrics(0x2000) != 0;

    public static Dictionary<uint, (string Name, uint Parent)> Processes()
    {
        var result = new Dictionary<uint, (string, uint)>();
        var snapshot = CreateToolhelp32Snapshot(2, 0);
        if (snapshot == -1) return result;
        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            for (var ok = Process32First(snapshot, ref entry); ok; ok = Process32Next(snapshot, ref entry))
                result[entry.Pid] = (Path.GetFileNameWithoutExtension(entry.ExeFile), entry.ParentPid);
        }
        finally
        {
            CloseHandle(snapshot);
        }
        return result;
    }

    public static int SmallIconSize => GetSystemMetrics(49);

    /// <summary>Bounds of every monitor, in physical pixels.</summary>
    public static List<System.Drawing.Rectangle> Monitors()
    {
        var result = new List<System.Drawing.Rectangle>();
        EnumDisplayMonitors(0, 0, (nint _, nint _, ref Rect r, nint _) =>
        {
            result.Add(System.Drawing.Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
            return true;
        }, 0);
        return result;
    }

    /// <summary>Hides the window from Alt+Tab and Task View.</summary>
    public static void MakeToolWindow(nint window)
    {
        const int exStyle = -20, toolWindow = 0x80;
        SetWindowLongPtr(window, exStyle, GetWindowLongPtr(window, exStyle) | toolWindow);
    }

    /// <summary>Puts the window above all others at the given place, in physical pixels.</summary>
    public static void PinTopmost(nint window, System.Drawing.Rectangle bounds)
    {
        const int topmost = -1;
        const uint noActivate = 0x10;
        SetWindowPos(window, topmost, bounds.X, bounds.Y, bounds.Width, bounds.Height, noActivate);
    }

    private delegate bool MonitorProc(nint monitor, nint context, ref Rect bounds, nint data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WtsInfo
    {
        public int State, SessionId;
        public int IncomingBytes, OutgoingBytes, IncomingFrames, OutgoingFrames, IncomingCompressed, OutgoingCompressed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string WinStation;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 17)] public string Domain;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string User;
        public long ConnectTime, DisconnectTime, LastInputTime, LogonTime, CurrentTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size, Usage, Pid;
        public nint HeapId;
        public uint ModuleId, Threads, ParentPid;
        public int Priority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExeFile;
    }

    [DllImport("user32.dll")] private static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] private static extern int GetKeyboardLayoutList(int count, [Out] nint[]? layouts);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint key, uint scanCode, byte[] state, [Out] char[] typed, int size, uint flags, nint layout);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInputInfo info);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(nint context, nint clip, MonitorProc proc, nint data);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint window, int index, nint value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", SetLastError = true)]
    private static extern bool WTSQuerySessionInformation(nint server, int session, int infoClass, out nint buffer, out int bytes);
    [DllImport("wtsapi32.dll")] private static extern void WTSFreeMemory(nint memory);
    [DllImport("kernel32.dll")] private static extern nint CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)] private static extern bool Process32First(nint snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)] private static extern bool Process32Next(nint snapshot, ref ProcessEntry entry);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint handle);
}
