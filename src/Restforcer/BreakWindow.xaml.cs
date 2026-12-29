using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Restforcer;

/// <summary>Covers one monitor for the length of a break.</summary>
public partial class BreakWindow : Window
{
    private const double DimOpacity = 0.25, AwakeOpacity = 0.6;
    private static readonly TimeSpan AwakeFor = TimeSpan.FromSeconds(3), MoveEvery = TimeSpan.FromMinutes(1);

    private readonly bool _oledFriendly;
    private bool _mayClose, _woken;
    private DateTimeOffset _dimAt, _moveAt;

    public BreakWindow(bool oledFriendly)
    {
        InitializeComponent();
        _oledFriendly = oledFriendly;
        if (oledFriendly) Background = Brushes.Black;
        WakeUp();
    }

    /// <summary>Makes a dimmed screen readable for a few seconds.</summary>
    public void WakeUp()
    {
        if (!_oledFriendly || _woken) return;
        _woken = true;
        Info.Opacity = AwakeOpacity;
    }

    /// <summary>Called every second: puts the window back on top if something got above it or moved it.</summary>
    public void Cover(System.Drawing.Rectangle bounds, DateTimeOffset until, DateTimeOffset now)
    {
        var left = TimeSpan.FromSeconds(Math.Ceiling((until - now).TotalSeconds));
        Countdown.Text = $"{(int)left.TotalMinutes}:{left.Seconds:00}";
        EndTime.Text = string.Format(Strings.Until, until.LocalDateTime);

        if (_oledFriendly) ProtectPixels(now);

        var handle = new WindowInteropHelper(this).EnsureHandle();
        if (!IsVisible)
        {
            Native.MakeToolWindow(handle);
            Native.PinTopmost(handle, bounds);
            Show();
        }
        Native.PinTopmost(handle, bounds);
    }

    private void ProtectPixels(DateTimeOffset now)
    {
        if (_woken) _dimAt = now + AwakeFor;
        _woken = false;
        if (now >= _dimAt) Info.Opacity = DimOpacity;

        if (_moveAt == default) _moveAt = now + MoveEvery;
        if (now < _moveAt) return;
        _moveAt = now + MoveEvery;
        // Burn-in comes from an image that stays put; keep a margin, because the text can get wider
        Info.RenderTransform = new TranslateTransform(
            (Random.Shared.NextDouble() - 0.5) * 0.9 * Math.Max(0, ActualWidth - Info.ActualWidth),
            (Random.Shared.NextDouble() - 0.5) * 0.9 * Math.Max(0, ActualHeight - Info.ActualHeight));
    }

    public void CloseForReal()
    {
        _mayClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = !_mayClose;
        base.OnClosing(e);
    }
}
