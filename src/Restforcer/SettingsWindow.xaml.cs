using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace Restforcer;

/// <summary>A schedule in the settings window, drawn as a ring of two hours, because all of them have the same share of rest.</summary>
public sealed record ScheduleCard(int Work, int Break, string Name, string Clock)
{
    // Ring length in stroke widths, the unit of dashes, for the 84 px ring with a 9 px stroke
    private const double Minute = Math.PI * (84 - 9) / 9 / 120;

    public bool Selected { get; set; }
    public bool Recommended { get; init; }
    public DoubleCollection Dashes => [Break * Minute, Work * Minute];
    public double DashOffset => Break * Minute;
    public string Numbers => $"{Work}/{Break}";
    public string WorkText => string.Format(Strings.WorkMinutes, Work);
    public string BreakText => string.Format(Strings.BreakMinutes, Break);
    public string Description => string.Format(Strings.ScheduleItem, Work, Break) + (Recommended ? ". " + Strings.Recommended : "");
}

/// <summary>A way to warn before a break, drawn as a small screen.</summary>
public sealed record WarningCard(WarningStyle Style, string Name, string Hint)
{
    public bool Selected { get; set; }
    public bool HasTimer => Style is WarningStyle.Countdown or WarningStyle.CardThenCountdown;
    public bool HasCard => Style is WarningStyle.Card or WarningStyle.CardThenCountdown;
    public bool HasGlow => Style == WarningStyle.Glow;
}

/// <summary>A sound theme in the settings window.</summary>
public sealed record SoundCard(SoundStyle Style, string Name, string Glyph)
{
    public bool Selected { get; set; }
}

/// <summary>A moment that has a sound, and the sound it has in the custom theme.</summary>
public sealed class SoundRow(SoundMoment moment, string name, CustomSound sound) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public SoundMoment Moment => moment;
    public string Name => name;
    public string Source => sound.File is { } file ? Path.GetFileName(file) : SettingsWindow.NameOf(sound.Style);

    public CustomSound Sound
    {
        get => sound;
        set
        {
            sound = value;
            PropertyChanged?.Invoke(this, new(nameof(Source)));
        }
    }

    public string ListenGlyph => Playing ? "\uE769" : "\uE768";
    public string ListenText => Playing ? Strings.StopListening : Strings.Listen;

    public bool Playing
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new(nameof(ListenGlyph)));
            PropertyChanged?.Invoke(this, new(nameof(ListenText)));
        }
    }
}

public partial class SettingsWindow : Window
{
    private readonly WarningCard[] _warnings =
    [
        new(WarningStyle.Countdown, Strings.WarningCountdown, Strings.WarningCountdownHint),
        new(WarningStyle.Card, Strings.WarningCard, Strings.WarningCardHint),
        new(WarningStyle.Glow, Strings.WarningGlow, Strings.WarningGlowHint),
        new(WarningStyle.CardThenCountdown, Strings.WarningCardThenCountdown, Strings.WarningCardThenCountdownHint),
    ];

    private readonly ScheduleCard[] _schedules =
    [
        new(25, 5, Strings.ScheduleShort, Strings.ClockHint25),
        new(50, 10, Strings.ScheduleHourly, Strings.ClockHint50) { Recommended = true },
        new(100, 20, Strings.ScheduleLong, Strings.ClockHint100),
    ];

    private readonly SoundCard[] _sounds =
    [
        new(SoundStyle.Glass, NameOf(SoundStyle.Glass), "\uE735"),
        new(SoundStyle.Marimba, NameOf(SoundStyle.Marimba), "\uE9D9"),
        new(SoundStyle.ElectricPiano, NameOf(SoundStyle.ElectricPiano), "\uE8D6"),
        new(SoundStyle.Kalimba, NameOf(SoundStyle.Kalimba), "\uE8BE"),
        new(SoundStyle.Spaceship, NameOf(SoundStyle.Spaceship), "\uE7C8"),
        new(SoundStyle.Electric, NameOf(SoundStyle.Electric), "\uE945"),
        new(SoundStyle.Drops, NameOf(SoundStyle.Drops), "\uEB42"),
        new(SoundStyle.Synthesizer, NameOf(SoundStyle.Synthesizer), "\uEC4F"),
        new(SoundStyle.Custom, NameOf(SoundStyle.Custom), "\uE70F"),
        new(SoundStyle.Off, NameOf(SoundStyle.Off), "\uE74F"),
    ];
    private readonly SoundRow[] _soundRows;
    private SoundStyle _soundStyle;
    private CancellationTokenSource _listening = new();

    private const int IconSize = 72; // Twice the size on the screen, for scaled displays

    public static string RenameSpoken => Strings.Spoken(Strings.Rename);

    private readonly State _state;
    private readonly Action _save;
    private readonly Settings _settings;
    private readonly ObservableCollection<CallTile> _tiles;
    private readonly List<(string Id, string? Exe)> _startMenu = InstalledApps.StartMenu();

    public SettingsWindow(State state, Action save)
    {
        InitializeComponent();
        Strings.ApplyTo(this);
        _state = state;
        _save = save;

        Sections.SelectionChanged += (_, _) =>
        {
            for (var i = 0; i < Pages.Children.Count; i++)
                Pages.Children[i].Visibility = i == Sections.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
        };
        Sections.SelectedIndex = 0;
        // For screen readers, without the access key marks
        string[] names = [Strings.SectionBreaks, Strings.SectionCalls, Strings.SectionAppearance, Strings.SectionSounds];
        for (var i = 0; i < names.Length; i++)
            AutomationProperties.SetName((ListBoxItem)Sections.Items[i], Strings.Spoken(names[i]));
        Loaded += (_, _) => ((ListBoxItem)Sections.SelectedItem).Focus();
        AccessKeys.Attach(this);

        var settings = _settings = state.Pending ?? state.Active;
        var schedule = _schedules.FirstOrDefault(s => s.Work == settings.Work.TotalMinutes) ?? _schedules[0];
        schedule.Selected = true;
        ClockHint.Text = schedule.Clock;
        ScheduleCards.ItemsSource = _schedules;
        IdleCounting.IsChecked = settings.Counting == Counting.Idle;
        ClockCounting.IsChecked = settings.Counting == Counting.Clock;

        _tiles = new(CallApps.Tiles(settings, app => InstalledApps.Find(_startMenu, app)));
        foreach (var tile in _tiles) tile.Icon = InstalledApps.Icon(tile.Path, IconSize);
        AppTiles.Collection = _tiles;

        LanguageChoice.ItemsSource = Strings.Languages.Select(NativeName).Prepend(Strings.LanguageOfWindows).ToArray();
        LanguageChoice.SelectedIndex = Array.IndexOf(Strings.Languages, state.Language) + 1;

        OledFriendly.IsChecked = state.OledFriendly;
        var sounds = _sounds.FirstOrDefault(s => s.Style == state.SoundStyle) ?? _sounds[0];
        sounds.Selected = true;
        _soundStyle = sounds.Style;
        SoundCards.ItemsSource = _sounds;
        string[] moments =
        [
            string.Format(Strings.SoundBefore, 3), string.Format(Strings.SoundBefore, 2), string.Format(Strings.SoundBefore, 1),
            Strings.SoundStart, Strings.SoundEnd,
        ];
        SoundRows.ItemsSource = _soundRows = [.. moments.Select((name, i) => new SoundRow((SoundMoment)i, name, state.CustomSounds[i]))];
        ShowSoundRows();
        Closed += (_, _) => StopSounds();
        (_warnings.FirstOrDefault(w => w.Style == state.WarningStyle) ?? _warnings[0]).Selected = true;
        WarningCards.ItemsSource = _warnings;

        BreaksNote.Text = CallsNote.Text = state.Configured
            ? Strings.AppliesAfterBreak
            : Strings.AppliesAtOnce;
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        var schedule = _schedules.Single(s => s.Selected);
        var settings = CallApps.Apply(_settings, _tiles) with
        {
            Work = TimeSpan.FromMinutes(schedule.Work),
            Break = TimeSpan.FromMinutes(schedule.Break),
            Counting = ClockCounting.IsChecked == true ? Counting.Clock : Counting.Idle,
        };
        if (_state.Configured) _state.Pending = settings;
        else _state.Active = settings;
        _state.Configured = true;
        // Unlike the rest, these can't be used to dodge a break, so they don't wait
        _state.Language = LanguageChoice.SelectedIndex > 0 ? Strings.Languages[LanguageChoice.SelectedIndex - 1] : null;
        Strings.Use(_state.Language);
        _state.OledFriendly = OledFriendly.IsChecked == true;
        _state.SoundStyle = _soundStyle;
        _state.CustomSounds = [.. _soundRows.Select(row => row.Sound)];
        _state.WarningStyle = _warnings.Single(w => w.Selected).Style;
        _save();
        Close();
    }

    private void SelectSection(object sender, KeyboardFocusChangedEventArgs e) => ((ListBoxItem)sender).IsSelected = true;

    private void ScheduleChosen(object sender, RoutedEventArgs e) =>
        ClockHint.Text = ((ScheduleCard)((RadioButton)sender).DataContext).Clock;

    private void WarningChosen(object sender, RoutedEventArgs e)
    {
        var button = (RadioButton)sender;
        // Also called when a tile is loaded, because the first choice is made before the events are connected
        if (button.IsChecked != true) return;
        WarningHint.Text = ((WarningCard)button.DataContext).Hint;
        WarningTitle.Target = button;
    }

    public static string NameOf(SoundStyle style) => style switch
    {
        SoundStyle.Marimba => Strings.SoundMarimba,
        SoundStyle.ElectricPiano => Strings.SoundElectricPiano,
        SoundStyle.Kalimba => Strings.SoundKalimba,
        SoundStyle.Spaceship => Strings.SoundSpaceship,
        SoundStyle.Electric => Strings.SoundElectric,
        SoundStyle.Drops => Strings.SoundDrops,
        SoundStyle.Synthesizer => Strings.SoundSynthesizer,
        SoundStyle.Custom => Strings.SoundCustom,
        SoundStyle.Off => Strings.SoundOff,
        _ => Strings.SoundGlass,
    };

    private void SoundChosen(object sender, RoutedEventArgs e)
    {
        var button = (RadioButton)sender;
        if (button.IsChecked != true) return;
        SoundTitle.Target = button;
        var style = ((SoundCard)button.DataContext).Style;
        // Also called when a tile is loaded: be silent then
        if (style == _soundStyle) return;
        _soundStyle = style;
        ShowSoundRows();
        // Someone who makes a theme picks the sounds first
        PlaySounds(style is SoundStyle.Custom or SoundStyle.Off ? [] : _soundRows);
    }

    private void ShowSoundRows()
    {
        SoundRows.Visibility = _soundStyle == SoundStyle.Off ? Visibility.Collapsed : Visibility.Visible;
        SoundRows.Tag = _soundStyle == SoundStyle.Custom;
        CustomHint.Visibility = _soundStyle == SoundStyle.Custom ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Plays from this sound to the last one.</summary>
    private void ListenOrStop(object sender, RoutedEventArgs e)
    {
        var row = (SoundRow)((Button)sender).Tag;
        PlaySounds(row.Playing ? [] : _soundRows[(int)row.Moment..]);
    }

    public void StopSounds() => PlaySounds();

    /// <summary>Takes the place of what is playing.</summary>
    private async void PlaySounds(params SoundRow[] rows)
    {
        _listening.Cancel();
        foreach (var row in _soundRows) row.Playing = false;
        var stop = (_listening = new()).Token;
        var style = _soundStyle;
        foreach (var row in rows)
        {
            row.Playing = true;
            await Sounds.Play(style == SoundStyle.Custom ? row.Sound : new CustomSound(style), row.Moment, stop);
            // The buttons belong to whoever stopped this
            if (stop.IsCancellationRequested) return;
            row.Playing = false;
        }
    }

    private void OpenSoundMenu(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var row = (SoundRow)button.Tag;
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        void Choose(CustomSound sound)
        {
            row.Sound = sound;
            PlaySounds(row);
        }
        foreach (var style in _sounds.Select(s => s.Style).Where(s => s != SoundStyle.Custom))
        {
            var item = new MenuItem { Header = NameOf(style), IsChecked = row.Sound == new CustomSound(style) };
            item.Click += (_, _) => Choose(new CustomSound(style));
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var choose = new MenuItem { Header = Strings.ChooseFile, IsChecked = row.Sound.File is not null };
        choose.Click += (_, _) =>
        {
            var dialog = new OpenFileDialog { Filter = Strings.AudioFiles + "|*.wav;*.mp3;*.m4a;*.aac;*.wma;*.flac", FileName = row.Sound.File ?? "" };
            if (dialog.ShowDialog(this) == true) Choose(new CustomSound(SoundStyle.Glass, dialog.FileName));
        };
        menu.Items.Add(choose);
        Strings.ApplyTo(menu);
        AccessKeys.Attach(menu);
        menu.IsOpen = true;
    }

    private void OpenAddMenu(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = AddApp, Placement = PlacementMode.Bottom };
        var running = InstalledApps.Running()
            .Where(exe => !CallApps.Has(_tiles, Path.GetFileNameWithoutExtension(exe))).ToArray();
        if (running.Length > 0) menu.Items.Add(new MenuItem { Header = Strings.OpenApps, IsEnabled = false });
        foreach (var exe in running)
        {
            var item = new MenuItem
            {
                // Not a plain string: an underscore in it would turn into an access key
                Header = new TextBlock { Text = InstalledApps.NameOf(exe) },
                Icon = new Image { Source = InstalledApps.Icon(exe, 32), Width = 16, Height = 16 },
                ToolTip = exe,
            };
            item.Click += (_, _) => Add(exe);
            menu.Items.Add(item);
        }
        if (running.Length > 0) menu.Items.Add(new Separator());
        var choose = new MenuItem { Header = Strings.ChooseProgram };
        choose.Click += (_, _) =>
        {
            var dialog = new OpenFileDialog { Filter = Strings.Programs + "|*.exe" };
            if (dialog.ShowDialog(this) == true) Add(dialog.FileName);
        };
        menu.Items.Add(choose);
        Strings.ApplyTo(menu);
        AccessKeys.Attach(menu);
        menu.IsOpen = true;
    }

    private void Add(string exe)
    {
        var process = Path.GetFileNameWithoutExtension(exe);
        var tile = _tiles.FirstOrDefault(t => CallApps.Has([t], process));
        if (tile is null)
        {
            var path = InstalledApps.Lasting(_startMenu, exe);
            tile = new CallTile(InstalledApps.NameOf(exe), [process], path, custom: true) { Icon = InstalledApps.Icon(path, IconSize) };
            _tiles.Add(tile);
            TilesScroll.ScrollToEnd();
        }
        tile.Selected = true;
    }

    private void OpenTileMenu(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var tile = (CallTile)button.Tag;
        var rename = new MenuItem { Header = Strings.Rename };
        rename.Click += (_, _) => tile.Renaming = true;
        var remove = new MenuItem { Header = Strings.Remove };
        remove.Click += (_, _) => _tiles.Remove(tile);
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom, Items = { rename, remove } };
        Strings.ApplyTo(menu);
        AccessKeys.Attach(menu);
        menu.IsOpen = true;
    }

    private void StartRenaming(object sender, DependencyPropertyChangedEventArgs e)
    {
        var box = (TextBox)sender;
        if (!box.IsVisible || !((CallTile)box.Tag).Renaming) return;
        box.Text = ((CallTile)box.Tag).Name;
        // The closing menu gives the focus back first
        Dispatcher.BeginInvoke(() =>
        {
            box.Focus();
            box.SelectAll();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void RenamingKey(object sender, KeyEventArgs e)
    {
        var box = (TextBox)sender;
        if (e.Key is not (Key.Enter or Key.Escape)) return;
        // Otherwise Enter would save and Escape would close the window
        e.Handled = true;
        if (e.Key == Key.Escape) box.Text = "";
        FinishRenaming(box);
    }

    private void FinishRenaming(object sender, KeyboardFocusChangedEventArgs e) => FinishRenaming((TextBox)sender);

    private static void FinishRenaming(TextBox box)
    {
        var tile = (CallTile)box.Tag;
        if (tile.Renaming && !string.IsNullOrWhiteSpace(box.Text)) tile.Name = box.Text.Trim();
        tile.Renaming = false;
    }

    private static string NativeName(string language)
    {
        var culture = new CultureInfo(language);
        return culture.TextInfo.ToUpper(culture.NativeName[0]) + culture.NativeName[1..];
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();
}
