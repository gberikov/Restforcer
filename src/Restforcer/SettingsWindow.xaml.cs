using System.IO;
using System.Windows;

namespace Restforcer;

public partial class SettingsWindow : Window
{
    private static readonly (string Name, int Work, int Break, string Clock)[] Schedules =
    [
        ("25 минут работы, 5 минут отдыха", 25, 5, "Перерывы в :25 и :55 каждого часа"),
        ("50 минут работы, 10 минут отдыха", 50, 10, "Перерывы в :50 каждого часа"),
        ("100 минут работы, 20 минут отдыха", 100, 20, "Перерывы раз в два часа: 09:40, 11:40, 13:40 и так далее"),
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
        Schedule.ItemsSource = Schedules.Select(s => s.Name).ToArray();
        Schedule.SelectedIndex = Math.Max(0, Array.FindIndex(Schedules, s => s.Work == settings.Work.TotalMinutes));
        IdleCounting.IsChecked = settings.Counting == Counting.Idle;
        ClockCounting.IsChecked = settings.Counting == Counting.Clock;
        CallApps.Text = string.Join(Environment.NewLine, settings.CallApps);

        var recording = Microphone.Users();
        Recording.Text = recording.Count > 0
            ? $"Сейчас микрофон занимают: {string.Join(", ", recording)}"
            : "Сейчас микрофон никто не занимает. Чтобы узнать имя приложения, откройте это окно во время звонка.";
        Note.Text = state.Configured
            ? "Изменения вступят в силу после ближайшего перерыва."
            : "Сейчас настройки применятся сразу. В следующий раз изменения будут ждать конца ближайшего перерыва.";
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
