using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;

namespace Restforcer;

/// <summary>Covers one monitor for the length of a break.</summary>
public partial class BreakWindow : Window
{
    private bool _mayClose;

    public BreakWindow() => InitializeComponent();

    /// <summary>Called every second: puts the window back on top if something got above it or moved it.</summary>
    public void Cover(System.Drawing.Rectangle bounds, DateTimeOffset until, DateTimeOffset now)
    {
        var left = TimeSpan.FromSeconds(Math.Ceiling((until - now).TotalSeconds));
        Countdown.Text = $"{(int)left.TotalMinutes}:{left.Seconds:00}";
        EndTime.Text = string.Format(Strings.Until, until.LocalDateTime);

        var handle = new WindowInteropHelper(this).EnsureHandle();
        if (!IsVisible)
        {
            Native.MakeToolWindow(handle);
            Native.PinTopmost(handle, bounds);
            Show();
        }
        Native.PinTopmost(handle, bounds);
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
