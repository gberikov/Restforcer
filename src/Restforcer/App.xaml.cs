using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using H.NotifyIcon;
using H.NotifyIcon.Core;
using Microsoft.Win32;

namespace Restforcer;

public partial class App : Application
{
    private static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(30), RefreshIdeasEvery = TimeSpan.FromHours(1),
        CheckUpdatesEvery = TimeSpan.FromHours(6);

    private readonly EventWaitHandle _quit;
    private readonly string _path, _folder;
    private readonly State _state;
    private readonly Scheduler _scheduler;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<BreakWindow> _breakWindows = [];
    private readonly List<WarningWindow> _warningWindows = [];
    private readonly InputBlocker _blocker = new();

    private TaskbarIcon _tray = null!;
    private MenuItem _statusItem = null!, _settingsItem = null!, _quitItem = null!;
    private SettingsWindow? _settingsWindow;
    private Process _guard = null!;
    private DateTimeOffset _savedAt, _ideasRefreshedAt, _updatesCheckedAt;
    private volatile string? _downloadedVersion;
    private Warning _warning;
    private SoundMoment? _warnedMoment;
    private Task _sound = Task.CompletedTask;
    private bool _blocking;

    public App(EventWaitHandle quit)
    {
        _quit = quit;
        _path = Program.Demo
            ? Path.Combine(Path.GetTempPath(), "Restforcer.Demo", "state.json")
            : Path.Combine(Program.DataFolder, "state.json");
        _folder = Path.GetDirectoryName(_path)!;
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
        // From the Store this lands in a private copy of the registry and does nothing: store/AppxManifest.xml starts the app
        using (var run = Registry.CurrentUser.CreateSubKey(Program.AutostartKey))
            run.SetValue("Restforcer", $"\"{Environment.ProcessPath}\"");
#endif
        CreateTray();
        _blocker.MouseMoved += () => _breakWindows.ForEach(w => w.WakeUp());
        _blocker.KeyPressed += () => _breakWindows.ForEach(w => w.Refuse());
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

        if (status.Blocking && !_blocking)
        {
            // Or the end of a break could be heard during it
            _settingsWindow?.StopSounds();
            Play(SoundMoment.BreakStart);
        }
        if (status.Blocking) ShowBreak(status.Until, now);
        else if (_blocking) EndBreak();

        var left = status.Until - now;
        UpdateTray(status, left);
        var free = !status.Blocking && !status.InCall;
        Warn(free, left);
        if (free) TellAboutUpdate();

        if (status.Blocking != _blocking || now - _savedAt >= SaveEvery || status.Quit)
        {
            _state.Save(_path);
            _savedAt = now;
        }
        _blocking = status.Blocking;

        if (now - _ideasRefreshedAt >= RefreshIdeasEvery)
        {
            _ideasRefreshedAt = now;
            var language = Strings.CurrentCode();
            // Off this thread: it serves the input hooks, and the first request can stall on finding a proxy
            Task.Run(() => Ideas.RefreshAsync(_folder, language));
        }
        if (now - _updatesCheckedAt >= CheckUpdatesEvery)
        {
            _updatesCheckedAt = now;
            Task.Run(async () => _downloadedVersion = await Updates.DownloadAsync() ?? _downloadedVersion);
        }
        if (status.Quit) Quit();
    }

    private void ShowBreak(DateTimeOffset until, DateTimeOffset now)
    {
        var screens = Native.Monitors();
        // A monitor was plugged in or out
        while (_breakWindows.Count > screens.Count)
        {
            _breakWindows[^1].CloseForReal();
            _breakWindows.RemoveAt(_breakWindows.Count - 1);
        }
        while (_breakWindows.Count < screens.Count)
            _breakWindows.Add(new BreakWindow(_state.Active.Break, _state.OledFriendly, Ideas.Load(_folder, Strings.CurrentCode())));

        for (var i = 0; i < screens.Count; i++) _breakWindows[i].Cover(screens[i], until, now);
        // Low-level hooks get nothing while a window with admin rights has the focus, so take it
        if (!_breakWindows.Any(w => w.IsActive)) _breakWindows[0].Activate();
        _blocker.Block();
    }

    private void EndBreak()
    {
        _blocker.Dispose();
        foreach (var window in _breakWindows) window.FadeAway();
        _breakWindows.Clear();
        Play(SoundMoment.BreakEnd);
    }

    /// <summary>In windows of its own: "Do not disturb" hides the notifications of Windows.</summary>
    private void Warn(bool free, TimeSpan left)
    {
        var warning = free ? WarningWindow.At(_state.WarningStyle, left) : Warning.None;
        var moment = Sounds.Before(left);
        var nudge = warning != Warning.None && (warning != _warning || moment != _warnedMoment);
        // Every minute has a sound, also when there is nothing to see yet: the glow comes only in the last one
        if (free && moment is { } sound && (nudge || moment != _warnedMoment)) Play(sound);
        _warnedMoment = moment;

        var screens = warning == Warning.None ? [] : Native.Monitors();
        if (warning != _warning || screens.Count != _warningWindows.Count)
        {
            foreach (var window in _warningWindows) window.FadeAway();
            _warningWindows.Clear();
            foreach (var _ in screens) _warningWindows.Add(new WarningWindow(warning));
            _warning = warning;
        }
        for (var i = 0; i < screens.Count; i++)
            _warningWindows[i].Update(screens[i], left, string.Format(Strings.BreakSoonText, Format(left)), nudge);
    }

    private void Play(SoundMoment moment) => _sound = Sounds.Play(
        _state.SoundStyle == SoundStyle.Custom ? _state.CustomSounds[(int)moment] : new CustomSound(_state.SoundStyle), moment);

    private void TellAboutUpdate()
    {
        // It doesn't stay in the notification centre, so wait until there is someone to see it
        if (_downloadedVersion is not { } version || Native.IdleTime() > TimeSpan.FromSeconds(10)) return;
        WithTaskbar(() =>
        {
            _tray.ShowNotification(string.Format(Strings.UpdateReadyTitle, version), Strings.UpdateReadyText,
                NotificationIcon.Info, sound: false, respectQuietTime: false);
            _downloadedVersion = null;
        });
    }

    private void CreateTray()
    {
        _statusItem = new MenuItem { IsEnabled = false };
        _quitItem = new MenuItem { IsCheckable = true, IsChecked = _state.QuitRequested };
        _quitItem.Click += (_, _) =>
        {
            _state.QuitRequested = _quitItem.IsChecked;
            _state.Save(_path);
        };
        _settingsItem = new MenuItem();
        _settingsItem.Click += (_, _) => OpenSettings();
        var menu = new ContextMenu
        {
            FontFamily = new FontFamily("Segoe UI"),
            Items = { _statusItem, new Separator(), _settingsItem, _quitItem },
        };

        AccessKeys.Attach(menu);

        using var icon = GetResourceStream(new Uri("app.ico", UriKind.Relative)).Stream;
        _tray = new TaskbarIcon
        {
            Icon = new System.Drawing.Icon(icon, Native.SmallIconSize, Native.SmallIconSize),
            ContextMenu = menu,
        };
        _tray.TrayMouseDoubleClick += (_, _) => OpenSettings();
        _tray.TrayKeyboardKeySelect += (_, _) => OpenSettings();
        _tray.TrayKeyboardContextMenu += (_, _) =>
        {
            // Windows sends this for a right click too, when the menu is already open at the mouse
            if (menu.IsOpen) return;
            _tray.ShowContextMenu(Native.TrayIconLocation(_tray.TrayIcon.WindowHandle, _tray.TrayIcon.Id) ?? TrayInfo.GetTrayLocation(0));
        };
    }

    private void UpdateTray(Status status, TimeSpan left)
    {
        _statusItem.Header = status switch
        {
            { Blocking: true } => string.Format(Strings.StatusOnBreak, Format(left)),
            { InCall: true } when left <= TimeSpan.Zero => Strings.StatusWaitingForCall,
            _ => string.Format(Strings.StatusNextBreak, Format(left)),
        };
        // Set every time, because the language can change while running
        Strings.ApplyTo(_tray.ContextMenu!);
        _settingsItem.Header = Strings.OpenSettings;
        _quitItem.Header = Strings.QuitAfterBreak;
        WithTaskbar(() =>
        {
            // Does nothing once the icon is there. Efficiency mode would slow the input hooks down, and Windows drops slow hooks
            _tray.ForceCreate(enablesEfficiencyMode: false);
            _tray.ToolTipText = "Restforcer: " + _statusItem.Header;
        });
    }

    /// <summary>There is no taskbar while Windows is still signing in or Explorer restarts; the next tick tries again.</summary>
    private static void WithTaskbar(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            // Breaks matter more than the icon
        }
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

    private async void Quit()
    {
        _timer.Stop();
        // Let the break screen fade and the sound finish first
        await Task.WhenAll(Task.Delay(BreakWindow.FadeOut), _sound);
        _quit.Set();
        _tray.Dispose();
        Shutdown();
    }

    /// <summary>Rounds up, so the countdown shows zero only when time is up.</summary>
    private static string Format(TimeSpan left) => left > TimeSpan.FromMinutes(1)
        ? string.Format(Strings.Minutes, Math.Ceiling(left.TotalMinutes))
        : string.Format(Strings.Seconds, Math.Max(0, Math.Ceiling(left.TotalSeconds)));
}
