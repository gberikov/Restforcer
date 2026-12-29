using System.IO;
using System.Windows;

namespace Restforcer;

public partial class SettingsWindow : Window
{
    private static readonly (int Work, int Break, string Clock)[] Schedules =
    [
        (25, 5, Strings.ClockHint25),
        (50, 10, Strings.ClockHint50),
        (100, 20, Strings.ClockHint100),
    ];

    private readonly State _state;
    private readonly Action _save;

    public SettingsWindow(State state, Action save)
    {
        InitializeComponent();
        _state = state;
        _save = save;

        var settings = state.Pending ?? state.Active;
        Schedule.SelectionChanged += (_, _) => ClockHint.Text = Schedules[Schedule.SelectedIndex].Clock;
        Schedule.ItemsSource = Schedules.Select(s => string.Format(Strings.ScheduleItem, s.Work, s.Break)).ToArray();
        Schedule.SelectedIndex = Math.Max(0, Array.FindIndex(Schedules, s => s.Work == settings.Work.TotalMinutes));
        IdleCounting.IsChecked = settings.Counting == Counting.Idle;
        ClockCounting.IsChecked = settings.Counting == Counting.Clock;
        CallApps.Text = string.Join(Environment.NewLine, settings.CallApps);

        var recording = Microphone.Users();
        Recording.Text = recording.Count > 0
            ? string.Format(Strings.MicrophoneUsed, string.Join(", ", recording))
            : Strings.MicrophoneFree;
        Note.Text = state.Configured
            ? Strings.AppliesAfterBreak
            : Strings.AppliesAtOnce;
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        var schedule = Schedules[Schedule.SelectedIndex];
        var settings = new Settings
        {
            Work = TimeSpan.FromMinutes(schedule.Work),
            Break = TimeSpan.FromMinutes(schedule.Break),
            Counting = ClockCounting.IsChecked == true ? Counting.Clock : Counting.Idle,
            CallApps = CallApps.Text
                .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(name => name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? Path.GetFileNameWithoutExtension(name) : name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray(),
        };
        if (_state.Configured) _state.Pending = settings;
        else _state.Active = settings;
        _state.Configured = true;
        _save();
        Close();
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();
}
