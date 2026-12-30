using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Interop;

namespace Restforcer;

/// <summary>How the user wants to be warned before a break.</summary>
public enum WarningStyle
{
    Countdown,
    Card,
    Glow,
    CardThenCountdown,
}

/// <summary>What is on the screen now.</summary>
public enum Warning
{
    None,
    Countdown,
    Card,
    Glow,
}

/// <summary>Announces a break on one monitor. Clicks go through it, and it never takes the focus.</summary>
public partial class WarningWindow : Window
{
    private static readonly TimeSpan Fade = TimeSpan.FromSeconds(1), CardFor = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan First = TimeSpan.FromMinutes(3), Last = TimeSpan.FromMinutes(1);
    private const double FullGlow = 0.8;

    private readonly Warning _warning;

    public WarningWindow(Warning warning)
    {
        InitializeComponent();
        Strings.ApplyTo(this);
        _warning = warning;
        var shown = warning switch
        {
            Warning.Countdown => (UIElement)Countdown,
            Warning.Card => Card,
            _ => Glow,
        };
        shown.Visibility = Visibility.Visible;
        Root.Opacity = 0;
    }

    public static Warning At(WarningStyle style, TimeSpan left)
    {
        if (left <= TimeSpan.Zero || left > First) return Warning.None;
        return style switch
        {
            WarningStyle.Card => CardAt(left),
            WarningStyle.Glow => left <= Last ? Warning.Glow : Warning.None,
            WarningStyle.CardThenCountdown => left <= Last ? Warning.Countdown : CardAt(left),
            _ => Warning.Countdown,
        };
    }

    /// <summary>For a few seconds at every full minute.</summary>
    private static Warning CardAt(TimeSpan left)
    {
        var minute = TimeSpan.FromMinutes(Math.Ceiling(left.TotalMinutes));
        return minute - left < CardFor ? Warning.Card : Warning.None;
    }

    /// <summary>Called every second.</summary>
    /// <param name="bounds">The monitor, in physical pixels.</param>
    /// <param name="text">How long is left, in words.</param>
    public void Update(System.Drawing.Rectangle bounds, TimeSpan left, string text)
    {
        CountdownText.Text = BreakWindow.Clock(left);
        CountdownRing.StrokeDashArray = BreakWindow.Dashes(CountdownRing.StrokeThickness, 36, left / First);
        CardRing.StrokeDashArray = BreakWindow.Dashes(CardRing.StrokeThickness, 68, left / First);
        CardText.Text = text;
        // In steps: animating a transparent window as big as the screen would keep the processor busy for a minute
        if (_warning == Warning.Glow) Root.Opacity = FullGlow * (1 - left / Last);

        var handle = new WindowInteropHelper(this).EnsureHandle();
        var place = Place(bounds);
        if (!IsVisible)
        {
            Native.MakeGhost(handle);
            Native.PinTopmost(handle, place);
            Show();
            if (_warning != Warning.Glow) Root.BeginAnimation(OpacityProperty, BreakWindow.Ease(1, Fade));
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseNotificationEvent(AutomationNotificationKind.Other,
                AutomationNotificationProcessing.ImportantMostRecent, text, "Restforcer.BreakSoon");
        }
        Native.PinTopmost(handle, place);
    }

    private System.Drawing.Rectangle Place(System.Drawing.Rectangle bounds)
    {
        if (_warning == Warning.Glow) return bounds;
        var (area, scale) = Native.WorkArea(bounds);
        var (width, height) = _warning == Warning.Card ? ((int)(420 * scale), (int)(180 * scale)) : ((int)(200 * scale), (int)(84 * scale));
        return _warning == Warning.Card
            // Where Windows shows its notifications
            ? new(FlowDirection == FlowDirection.RightToLeft ? area.Left : area.Right - width, area.Bottom - height, width, height)
            : new(area.Left + (area.Width - width) / 2, area.Top, width, height);
    }

    public void FadeAway()
    {
        var fade = BreakWindow.Ease(0, Fade);
        fade.Completed += (_, _) => Close();
        Root.BeginAnimation(OpacityProperty, fade);
    }
}
