using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Restforcer;

/// <summary>Covers one monitor for the length of a break.</summary>
public partial class BreakWindow : Window
{
    private const double DimOpacity = 0.1, AwakeOpacity = 0.6;
    private static readonly TimeSpan AwakeFor = TimeSpan.FromSeconds(3), IdeaFade = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan WakeFade = TimeSpan.FromSeconds(0.4), DimFade = TimeSpan.FromSeconds(1.5),
        RefuseFor = TimeSpan.FromSeconds(0.6);
    private static readonly TimeSpan FadeIn = TimeSpan.FromSeconds(2.5);
    public static readonly TimeSpan FadeOut = TimeSpan.FromSeconds(1.5);

    /// <summary>How much of the screen behind the window is hidden, from 0 to 1.</summary>
    private static readonly DependencyProperty CoverageProperty = DependencyProperty.Register("Coverage", typeof(double),
        typeof(BreakWindow), new PropertyMetadata(0.0, (window, e) =>
            Native.SetOpacity(new WindowInteropHelper((Window)window).Handle, (double)e.NewValue)));

    private readonly bool _oledFriendly;
    private bool _mayClose, _woken, _refusing;
    private double _opacity = AwakeOpacity;
    private DateTimeOffset _dimAt;
    private string? _idea;

    private readonly TimeSpan _length;
    private readonly string[] _ideas;

    /// <param name="length">A whole break, which is a full ring; after a call only a part of it may be left.</param>
    public BreakWindow(TimeSpan length, bool oledFriendly, string[] ideas)
    {
        InitializeComponent();
        // Not the whole window: the ring must not be mirrored
        Strings.ApplyTo(EndTime);
        Strings.ApplyTo(Idea);
        _length = length;
        _ideas = ideas;
        _oledFriendly = oledFriendly;
        if (!oledFriendly) return;
        Background = Brushes.Black;
        Info.Opacity = AwakeOpacity;
        _woken = true;
    }

    /// <summary>Makes a dimmed screen readable for a few seconds.</summary>
    public void WakeUp()
    {
        if (!_oledFriendly || _woken) return;
        _woken = true;
        FadeTo(AwakeOpacity, WakeFade);
    }

    /// <summary>Answers a key press: the end of the break shakes, like a password field does when the password is wrong.</summary>
    public void Refuse()
    {
        if (_refusing) return;
        _refusing = true;
        // A dimmed screen needs a moment before anything can be seen on it
        var start = _oledFriendly && _opacity == DimOpacity ? WakeFade / 2 : TimeSpan.Zero;
        WakeUp();

        var shake = Shake(26, start, RefuseFor);
        shake.Completed += (_, _) => _refusing = false;
        var place = new TranslateTransform();
        EndTime.RenderTransform = place;
        place.BeginAnimation(TranslateTransform.XProperty, shake);

        var color = new SolidColorBrush(((SolidColorBrush)EndTime.Foreground).Color);
        EndTime.Foreground = color;
        color.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(((SolidColorBrush)Countdown.Foreground).Color, RefuseFor / 2)
        {
            BeginTime = start,
            AutoReverse = true,
            FillBehavior = FillBehavior.Stop,
        });
    }

    /// <summary>From side to side, weaker and weaker.</summary>
    internal static DoubleAnimationUsingKeyFrames Shake(double width, TimeSpan start, TimeSpan duration)
    {
        var shake = new DoubleAnimationUsingKeyFrames { BeginTime = start, Duration = duration };
        double[] offsets = [0, -1, 1, -0.7, 0.7, -0.35, 0.35, 0];
        foreach (var offset in offsets)
            shake.KeyFrames.Add(new EasingDoubleKeyFrame(offset * width, KeyTime.Uniform, new SineEase { EasingMode = EasingMode.EaseInOut }));
        return shake;
    }

    private void FadeTo(double opacity, TimeSpan duration)
    {
        if (_opacity == opacity) return;
        _opacity = opacity;
        Info.BeginAnimation(OpacityProperty, Ease(opacity, duration));
    }

    internal static DoubleAnimation Ease(double to, TimeSpan duration) => new(to, duration)
    {
        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
    };

    /// <summary>Called every second: puts the window back on top if something got above it or moved it.</summary>
    public void Cover(System.Drawing.Rectangle bounds, DateTimeOffset until, DateTimeOffset now)
    {
        var left = until - now;
        Countdown.Text = Clock(left);
        Ring.StrokeDashArray = Dashes(Ring.StrokeThickness, 560, left / _length);
        EndTime.Text = string.Format(Strings.Until, until.LocalDateTime);

        ShowIdea(PickIdea(_ideas, until, left));

        if (_oledFriendly) Dim(now);

        var handle = new WindowInteropHelper(this).EnsureHandle();
        if (!IsVisible)
        {
            Native.PinTopmost(handle, bounds);
            Native.MakeOverlay(handle);
            Show();
            BeginAnimation(CoverageProperty, Ease(1, FadeIn));
        }
        Native.PinTopmost(handle, bounds);
    }

    /// <summary>Rounds up, so it shows zero only when time is up.</summary>
    internal static string Clock(TimeSpan left)
    {
        left = TimeSpan.FromSeconds(Math.Ceiling(left.TotalSeconds));
        return $"{(int)left.TotalMinutes}:{left.Seconds:00}";
    }

    /// <summary>Makes an outline of a circle a ring with only a share of it drawn.</summary>
    internal static DoubleCollection Dashes(double thickness, double diameter, double share)
    {
        // Dashes are measured in stroke widths
        var around = Math.PI * (diameter - thickness) / thickness;
        return [Math.Clamp(share, 0, 1) * around, around];
    }

    /// <summary>A new idea every minute, without repeats in a break. Seeded, so all monitors show the same one.</summary>
    public static string PickIdea(string[] ideas, DateTimeOffset until, TimeSpan left)
    {
        string[] shuffled = [.. ideas];
        new Random(until.GetHashCode()).Shuffle(shuffled);
        return shuffled[Math.Max(0, (int)Math.Ceiling(left.TotalMinutes) - 1) % shuffled.Length];
    }

    private void ShowIdea(string idea)
    {
        if (idea == _idea) return;
        var first = _idea is null;
        _idea = idea;
        if (first)
        {
            Idea.Text = idea;
            return;
        }
        var fade = Ease(0, IdeaFade);
        fade.Completed += (_, _) =>
        {
            Idea.Text = _idea;
            Idea.BeginAnimation(OpacityProperty, Ease(1, IdeaFade));
        };
        Idea.BeginAnimation(OpacityProperty, fade);
    }

    private void Dim(DateTimeOffset now)
    {
        if (_woken) _dimAt = now + AwakeFor;
        _woken = false;
        if (now >= _dimAt) FadeTo(DimOpacity, DimFade);
    }

    /// <summary>The break is over: the mouse already works on what is behind the window.</summary>
    public void FadeAway()
    {
        Native.LetClicksThrough(new WindowInteropHelper(this).Handle);
        var fade = Ease(0, FadeOut);
        fade.Completed += (_, _) => CloseForReal();
        BeginAnimation(CoverageProperty, fade);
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
