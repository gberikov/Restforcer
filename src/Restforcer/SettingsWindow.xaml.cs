using System.Globalization;
using System.IO;
using System.Windows;

namespace Restforcer;

public partial class SettingsWindow : Window
{
    private readonly (int Work, int Break, string Clock)[] Schedules =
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

        Sections.SelectionChanged += (_, _) =>
        {
            for (var i = 0; i < Pages.Children.Count; i++)
                Pages.Children[i].Visibility = i == Sections.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        };
        Sections.SelectedIndex = 0;

        var settings = state.Pending ?? state.Active;
        Schedule.SelectionChanged += (_, _) => ClockHint.Text = Schedules[Schedule.SelectedIndex].Clock;
        Schedule.ItemsSource = Schedules.Select(s => string.Format(Strings.ScheduleItem, s.Work, s.Break)).ToArray();
        Schedule.SelectedIndex = Math.Max(0, Array.FindIndex(Schedules, s => s.Work == settings.Work.TotalMinutes));
        IdleCounting.IsChecked = settings.Counting == Counting.Idle;
        ClockCounting.IsChecked = settings.Counting == Counting.Clock;
        CallApps.Text = string.Join(Environment.NewLine, settings.CallApps);

        LanguageChoice.ItemsSource = Strings.Languages.Select(NativeName).Prepend(Strings.LanguageOfWindows).ToArray();
        LanguageChoice.SelectedIndex = Array.IndexOf(Strings.Languages, state.Language) + 1;

        OledFriendly.IsChecked = state.OledFriendly;

        var recording = Microphone.Users();
        Recording.Text = recording.Count > 0
            ? string.Format(Strings.MicrophoneUsed, string.Join(", ", recording))
            : Strings.MicrophoneFree;
        BreaksNote.Text = CallsNote.Text = state.Configured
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
        // Unlike the rest, these can't be used to dodge a break, so they don't wait
        _state.Language = LanguageChoice.SelectedIndex > 0 ? Strings.Languages[LanguageChoice.SelectedIndex - 1] : null;
        Strings.Use(_state.Language);
        _state.OledFriendly = OledFriendly.IsChecked == true;
        _save();
        Close();
    }

    private static string NativeName(string language)
    {
        var culture = new CultureInfo(language);
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();
}
