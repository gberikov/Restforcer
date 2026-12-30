using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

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
    private static readonly TimeSpan SlideFor = TimeSpan.FromSeconds(0.7), ShakeFor = TimeSpan.FromSeconds(0.8), FlashFor = TimeSpan.FromSeconds(0.6);
    private static readonly Color Accent = Color.FromRgb(0xC2, 0x41, 0x0C);
    private static readonly TimeSpan First = TimeSpan.FromMinutes(3), Last = TimeSpan.FromMinutes(1);
    private const double FullGlow = 0.8;

    private readonly Warning _warning;

    public WarningWindow(Warning warning)
    {
        InitializeComponent();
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
    /// <param name="nudge">Whether to catch the eye now.</param>
    public void Update(System.Drawing.Rectangle bounds, TimeSpan left, string text, bool nudge)
    {
        // Every time, because the language can change while this is shown
        Strings.ApplyTo(this);
        Title = CardTitle.Text = Strings.BreakSoonTitle;
        CountdownText.Text = BreakWindow.Clock(left);
        CountdownRing.StrokeDashArray = BreakWindow.Dashes(CountdownRing.StrokeThickness, 36, left / First);
        CardRing.StrokeDashArray = BreakWindow.Dashes(CardRing.StrokeThickness, 68, left / First);
        CardText.Text = text;
        // In steps: animating a transparent window as big as the screen would keep the processor busy for a minute
        if (_warning == Warning.Glow) Root.Opacity = FullGlow * (1 - left / Last);

        var handle = new WindowInteropHelper(this).EnsureHandle();
        var place = Place(bounds);
        var first = !IsVisible;
        if (first)
        {
            Native.MakeGhost(handle);
            Native.PinTopmost(handle, place);
            Show();
            if (_warning != Warning.Glow) Root.BeginAnimation(OpacityProperty, BreakWindow.Ease(1, SlideFor / 2));
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseNotificationEvent(AutomationNotificationKind.Other,
                AutomationNotificationProcessing.ImportantMostRecent, text, "Restforcer.BreakSoon");
        }
        Native.PinTopmost(handle, place);
        if (nudge && _warning != Warning.Glow) Nudge(first);
    }

    /// <summary>Slides in when it is new, then shakes and flashes: a still plate is easy to miss at work.</summary>
    private void Nudge(bool slide)
    {
        var card = _warning == Warning.Card;
        var plate = card ? CardPlate : CountdownPlate;
        var place = new TranslateTransform();
        plate.RenderTransform = place;
        var start = slide ? SlideFor : TimeSpan.Zero;
        if (slide)
        {
            // From the nearest edge of the screen
            var (property, from) = card ? (TranslateTransform.XProperty, 420) : (TranslateTransform.YProperty, -84);
            place.BeginAnimation(property, new DoubleAnimation(from, 0, SlideFor) { EasingFunction = new BackEase { Amplitude = 0.3, EasingMode = EasingMode.EaseOut } });
        }
        // Waits for the slide, which would otherwise be cut off
        place.BeginAnimation(TranslateTransform.XProperty, BreakWindow.Shake(card ? 14 : 24, start, ShakeFor), HandoffBehavior.Compose);

        var color = new SolidColorBrush(((SolidColorBrush)plate.Background).Color);
        plate.Background = color;
        color.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(Accent, FlashFor)
        {
            BeginTime = start,
            AutoReverse = true,
            RepeatBehavior = new RepeatBehavior(2),
            FillBehavior = FillBehavior.Stop,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        });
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
