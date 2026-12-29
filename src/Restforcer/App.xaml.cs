using System.Diagnostics;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Restforcer;

public partial class App : Application
{
    private static readonly TimeSpan[] Warnings = [TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(10)];
    private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(30);

    private readonly EventWaitHandle _quit;
    private readonly string _path;
    private readonly State _state;
    private readonly Scheduler _scheduler;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<BreakWindow> _breakWindows = [];
    private readonly InputBlocker _blocker = new();

    private Forms.NotifyIcon _tray = null!;
    private Forms.ToolStripMenuItem _statusItem = null!, _settingsItem = null!, _quitItem = null!;
    private SettingsWindow? _settingsWindow;
    private Process _guard = null!;
    private DateTimeOffset _savedAt;
    private TimeSpan _left = TimeSpan.MaxValue;
    private bool _blocking;

    public App(EventWaitHandle quit)
    {
        _quit = quit;
        _path = Program.Demo
            ? Path.Combine(Path.GetTempPath(), "Restforcer.Demo", "state.json")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Restforcer", "state.json");
        _state = State.Load(_path);
        Strings.Use(_state.Language);
        if (Program.Demo)
        {
            _state.Active = _state.Active with { Work = TimeSpan.FromSeconds(20), Break = TimeSpan.FromSeconds(6) };
            _state.Configured = _state.QuitRequested = true;
        }
        _scheduler = new Scheduler(_state, Native.SessionStart());
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _guard = Program.StartGuard();
#if !DEBUG
        using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            run.SetValue("Restforcer", $"\"{Environment.ProcessPath}\"");
#endif
        CreateTray();
        _blocker.MouseMoved += () => _breakWindows.ForEach(w => w.WakeUp());
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
        Tick();
        if (!_state.Configured) OpenSettings();
    }

    private void Tick()
    {
        if (_guard.HasExited)
        {
            _guard.Dispose();
            _guard = Program.StartGuard();
        }

        var now = DateTimeOffset.Now;
        var recording = Microphone.Users();
        var status = _scheduler.Tick(now, now - Native.IdleTime(), _state.Active.CallApps.Any(recording.Contains));

        if (status.Blocking) ShowBreak(status.Until, now);
        else if (_blocking) EndBreak();

        var left = status.Until - now;
        if (!status.Blocking && !status.InCall) Warn(left);
        _left = left;
        UpdateTray(status, left);

        if (status.Blocking != _blocking || now - _savedAt >= SaveEvery || status.Quit)
        {
            _state.Save(_path);
            _savedAt = now;
        }
        _blocking = status.Blocking;
        if (status.Quit) Quit();
    }

    private void ShowBreak(DateTimeOffset until, DateTimeOffset now)
    {
        var screens = Forms.Screen.AllScreens;
        // A monitor was plugged in or out
        while (_breakWindows.Count > screens.Length)
        {
            _breakWindows[^1].CloseForReal();
            _breakWindows.RemoveAt(_breakWindows.Count - 1);
        }
        while (_breakWindows.Count < screens.Length) _breakWindows.Add(new BreakWindow(_state.OledFriendly));

        for (var i = 0; i < screens.Length; i++) _breakWindows[i].Cover(screens[i].Bounds, until, now);
        // Low-level hooks get nothing while a window with admin rights has the focus, so take it
        if (!_breakWindows.Any(w => w.IsActive)) _breakWindows[0].Activate();
        _blocker.Block();
    }

    private void EndBreak()
    {
        _blocker.Dispose();
        foreach (var window in _breakWindows) window.CloseForReal();
        _breakWindows.Clear();
        SystemSounds.Asterisk.Play();
    }

    private void Warn(TimeSpan left)
    {
        foreach (var threshold in Warnings)
        {
            if (_left <= threshold || left > threshold || left <= TimeSpan.Zero) continue;
            SystemSounds.Exclamation.Play();
            _tray.ShowBalloonTip(5000, Strings.BreakSoonTitle, string.Format(Strings.BreakSoonText, Format(left)), Forms.ToolTipIcon.Info);
        }
    }

    private void CreateTray()
    {
        _statusItem = new Forms.ToolStripMenuItem { Enabled = false };
        _quitItem = new Forms.ToolStripMenuItem { CheckOnClick = true, Checked = _state.QuitRequested };
        _quitItem.Click += (_, _) =>
        {
            _state.QuitRequested = _quitItem.Checked;
            _state.Save(_path);
        };
        _settingsItem = new Forms.ToolStripMenuItem();
        _settingsItem.Click += (_, _) => OpenSettings();
        var menu = new Forms.ContextMenuStrip();
        menu.Items.AddRange(_statusItem, new Forms.ToolStripSeparator(), _settingsItem, _quitItem);

        using var icon = GetResourceStream(new Uri("app.ico", UriKind.Relative)).Stream;
        _tray = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(icon, Forms.SystemInformation.SmallIconSize),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => OpenSettings();
    }

    private void UpdateTray(Status status, TimeSpan left)
    {
        _statusItem.Text = status switch
        {
            { Blocking: true } => string.Format(Strings.StatusOnBreak, Format(left)),
            { InCall: true } when left <= TimeSpan.Zero => Strings.StatusWaitingForCall,
            _ => string.Format(Strings.StatusNextBreak, Format(left)),
        };
        // Set every time, because the language can change while running
        _settingsItem.Text = Strings.OpenSettings;
        _quitItem.Text = Strings.QuitAfterBreak;
        _tray.Text = "Restforcer: " + _statusItem.Text;
    }

    private void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_state, () => _state.Save(_path));
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }
        _settingsWindow.Activate();
    }

    private void Quit()
    {
        _timer.Stop();
        _quit.Set();
        _tray.Dispose();
        Shutdown();
    }

    /// <summary>Rounds up, so the countdown shows zero only when time is up.</summary>
    private static string Format(TimeSpan left) => left > TimeSpan.FromMinutes(1)
        ? string.Format(Strings.Minutes, Math.Ceiling(left.TotalMinutes))
        : string.Format(Strings.Seconds, Math.Max(0, Math.Ceiling(left.TotalSeconds)));
}
