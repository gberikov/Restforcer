using System.Collections.ObjectModel;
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

    // In the order of SoundStyle
    private readonly string[] _sounds = [Strings.SoundElectric, Strings.SoundDrops, Strings.SoundSynthesizer, Strings.SoundOff];
    private int _listening;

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
        string[] names = [Strings.SectionBreaks, Strings.SectionCalls, Strings.SectionAppearance];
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
        SoundChoice.ItemsSource = _sounds;
        SoundChoice.SelectedIndex = Enum.IsDefined(state.SoundStyle) ? (int)state.SoundStyle : 0;
        Listen.IsEnabled = state.SoundStyle != SoundStyle.Off;
        SoundChoice.SelectionChanged += ListenToSounds;
        Closed += (_, _) => _listening++;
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
        _state.SoundStyle = (SoundStyle)SoundChoice.SelectedIndex;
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

    /// <summary>Plays the whole chosen set. Another choice or closing the window stops it after the current sound.</summary>
    private async void ListenToSounds(object sender, RoutedEventArgs e)
    {
        var listening = ++_listening;
        var sounds = SoundSet.Of((SoundStyle)SoundChoice.SelectedIndex);
        Listen.IsEnabled = sounds is not null;
        foreach (var chime in sounds?.All ?? [])
        {
            if (listening != _listening) return;
            await chime.Play();
        }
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
