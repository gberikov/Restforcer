using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Restforcer;

/// <summary>Swallows all keyboard and mouse input through low-level hooks. Needs a thread with a message loop.</summary>
public sealed class InputBlocker : IDisposable
{
    private const int KeyboardLowLevel = 13, MouseLowLevel = 14;
    private const int MouseMove = 0x200, KeyDown = 0x100, SysKeyDown = 0x104, KeyUp = 0x101, SysKeyUp = 0x105;
    private const int LeftUp = 0x202, RightUp = 0x205, MiddleUp = 0x208, ExtraUp = 0x20C;

    // A field, so the garbage collector doesn't free the delegate while Windows still calls it
    private readonly HookProc _proc;
    private nint _keyboard, _mouse;

    public InputBlocker() => _proc = Swallow;

    /// <summary>The user moved the mouse, although the pointer stayed put. Handlers must be quick: Windows waits for them.</summary>
    public event Action? MouseMoved;

    /// <summary>The user pressed a key, or holds it. As with the mouse, handlers must be quick.</summary>
    public event Action? KeyPressed;

    /// <summary>
    /// Installs the hooks, or reinstalls them. Call it regularly: Windows silently drops a hook whose thread was slow,
    /// and a hook installed later by another program would run first.
    /// </summary>
    public void Block()
    {
        var (oldKeyboard, oldMouse) = (_keyboard, _mouse);
        _keyboard = Install(KeyboardLowLevel);
        _mouse = Install(MouseLowLevel);
        Remove(oldKeyboard);
        Remove(oldMouse);
    }

    public void Dispose()
    {
        Remove(_keyboard);
        Remove(_mouse);
        _keyboard = _mouse = 0;
    }

    private nint Install(int type)
    {
        var hook = SetWindowsHookEx(type, _proc, GetModuleHandle(null), 0);
        return hook != 0 ? hook : throw new Win32Exception();
    }

    private static void Remove(nint hook)
    {
        if (hook != 0) UnhookWindowsHookEx(hook);
    }

    private nint Swallow(int code, nint message, nint data)
    {
        if (code >= 0 && message == MouseMove) MouseMoved?.Invoke();
        if (code >= 0 && message is (KeyDown or SysKeyDown)) KeyPressed?.Invoke();
        // Releases pass: a key or button held when the break began would otherwise stay stuck after it
        if (code < 0 || message is KeyUp or SysKeyUp or LeftUp or RightUp or MiddleUp or ExtraUp)
            return CallNextHookEx(0, code, message, data);
        return 1;
    }

    private delegate nint HookProc(int code, nint message, nint data);

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int type, HookProc proc, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandle(string? name);
}
