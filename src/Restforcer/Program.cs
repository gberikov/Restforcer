using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Velopack;

namespace Restforcer;

internal static class Program
{
    private const string GuardArg = "--guard", DemoArg = "--demo";

    /// <summary>Debug builds only: seconds instead of minutes, separate state, no autostart, quits after one break.</summary>
    public static bool Demo { get; private set; }

    public const string AutostartKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static readonly string DataFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Restforcer");

    private static string Suffix => Demo ? ".Demo" : "";

    [STAThread]
    private static void Main(string[] args)
    {
#if DEBUG
        Demo = args.Contains(DemoArg);
#endif
        // A downloaded update waits for the next start, which is when the user signs in. Neither the guard nor opening
        // the app once more counts: installing stops the copy that is running.
        var running = Mutex.TryOpenExisting("Restforcer.Running" + Suffix, out var other);
        other?.Dispose();
        VelopackApp.Build()
            .SetAutoApplyOnStartup(!running && args is not [GuardArg, ..])
            .OnBeforeUninstallFastCallback(_ => Forget())
            .Run();

        using var quit = new EventWaitHandle(false, EventResetMode.ManualReset, "Restforcer.Quit" + Suffix);
        if (args is [GuardArg, var pid, ..])
        {
            Guard(int.Parse(pid), quit);
            return;
        }

        using var single = new Mutex(false, "Restforcer.Running" + Suffix, out var first);
        if (!first) return;
        quit.Reset();
        var app = new App(quit);
        app.InitializeComponent();
        app.Run();
    }

    /// <summary>Leaves nothing behind when the app is uninstalled.</summary>
    private static void Forget()
    {
        using (var run = Registry.CurrentUser.OpenSubKey(AutostartKey, writable: true))
            run?.DeleteValue("Restforcer", throwOnMissingValue: false);
        if (Directory.Exists(DataFolder)) Directory.Delete(DataFolder, recursive: true);
    }

    public static Process StartGuard() => Start(GuardArg, Environment.ProcessId.ToString());

    /// <summary>Waits for the main process and starts it again unless it quit on purpose. The main process watches this one the same way.</summary>
    private static void Guard(int pid, EventWaitHandle quit)
    {
        try
        {
            using var main = Process.GetProcessById(pid);
            using var exited = new ManualResetEvent(false);
            exited.SafeWaitHandle = new SafeWaitHandle(main.Handle, ownsHandle: false);
            if (WaitHandle.WaitAny([quit, exited]) == 0) return;
        }
        catch (ArgumentException)
        {
            // Already gone
        }
        // Starting a program while Windows shuts down shows an error dialog, so let the session end first
        if (quit.WaitOne(TimeSpan.FromSeconds(1)) || Native.ShuttingDown) return;
        Start().Dispose();
    }

    private static Process Start(params string[] args) =>
        Process.Start(Environment.ProcessPath!, Demo ? [.. args, DemoArg] : args);
}
