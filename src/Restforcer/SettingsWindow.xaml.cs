using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Win32;

namespace Restforcer;

public partial class SettingsWindow : Window
{
    private readonly (int Work, int Break, string Clock)[] Schedules =
    [
        (25, 5, Strings.ClockHint25),
        (50, 10, Strings.ClockHint50),
        (100, 20, Strings.ClockHint100),
    ];

    private const int IconSize = 72; // Twice the size on the screen, for scaled displays

    private readonly State _state;
    private readonly Action _save;
    private readonly Settings _settings;
    private readonly ObservableCollection<CallTile> _tiles;
    private readonly List<(string Id, string? Exe)> _startMenu = InstalledApps.StartMenu();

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

        var settings = _settings = state.Pending ?? state.Active;
        Schedule.SelectionChanged += (_, _) => ClockHint.Text = Schedules[Schedule.SelectedIndex].Clock;
        Schedule.ItemsSource = Schedules.Select(s => string.Format(Strings.ScheduleItem, s.Work, s.Break)).ToArray();
        Schedule.SelectedIndex = Math.Max(0, Array.FindIndex(Schedules, s => s.Work == settings.Work.TotalMinutes));
        IdleCounting.IsChecked = settings.Counting == Counting.Idle;
        ClockCounting.IsChecked = settings.Counting == Counting.Clock;

        _tiles = new(CallApps.Tiles(settings, app => InstalledApps.Find(_startMenu, app)));
        foreach (var tile in _tiles) tile.Icon = InstalledApps.Icon(tile.Path, IconSize);
        AppTiles.Collection = _tiles;

        LanguageChoice.ItemsSource = Strings.Languages.Select(NativeName).Prepend(Strings.LanguageOfWindows).ToArray();
        LanguageChoice.SelectedIndex = Array.IndexOf(Strings.Languages, state.Language) + 1;

        OledFriendly.IsChecked = state.OledFriendly;

        BreaksNote.Text = CallsNote.Text = state.Configured
            ? Strings.AppliesAfterBreak
            : Strings.AppliesAtOnce;
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        var schedule = Schedules[Schedule.SelectedIndex];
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
        _save();
        Close();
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
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();
}
