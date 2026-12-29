using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Restforcer;

/// <summary>Makes access keys work in any keyboard layout: the Russian window understands Alt+З typed as Alt+P.</summary>
internal static class AccessKeys
{
    public static void Attach(Window window) => window.PreviewKeyDown += (_, e) =>
    {
        if (e.Key == Key.System && Keyboard.Modifiers == ModifierKeys.Alt)
            Press(PresentationSource.FromVisual(window), e.SystemKey, e);
    };

    /// <summary>In an open menu the letter works without Alt too.</summary>
    public static void Attach(ContextMenu menu) => menu.PreviewKeyDown += (_, e) =>
    {
        if (Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Alt)
            Press(menu, e.Key == Key.System ? e.SystemKey : e.Key, e);
    };

    private static void Press(object scope, Key key, KeyEventArgs e)
    {
        var letter = Native.Letters(KeyInterop.VirtualKeyFromKey(key)).FirstOrDefault(l => AccessKeyManager.IsKeyRegistered(scope, l));
        if (letter is null) return;
        AccessKeyManager.ProcessKey(scope, letter, false);
        e.Handled = true;
    }
}
