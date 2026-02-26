using Undock.Native;

namespace Undock;

/// <summary>
/// Hides the Windows 11 taskbar using ShowWindow(SW_HIDE).
/// The shell hook in ShellHookManager calls ReApply() on window activation
/// events to re-hide the taskbar if Windows made it visible again
/// (e.g., after Start Menu closes).
/// </summary>
internal sealed class TaskbarHider : IDisposable
{
    private readonly List<IntPtr> _taskbarHandles = new();
    private bool _isHidden;

    public void Hide()
    {
        if (_isHidden) return;

        // Primary taskbar
        var primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero)
        {
            _taskbarHandles.Add(primary);
            NativeMethods.ShowWindow(primary, NativeConstants.SW_HIDE);
        }

        // Secondary taskbars (one per additional monitor)
        IntPtr secondary = IntPtr.Zero;
        while (true)
        {
            secondary = NativeMethods.FindWindowEx(
                IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero) break;
            _taskbarHandles.Add(secondary);
            NativeMethods.ShowWindow(secondary, NativeConstants.SW_HIDE);
        }

        _isHidden = true;
    }

    /// <summary>
    /// Re-hide taskbars if Windows made them visible again.
    /// Called by ShellHookManager on shell events.
    /// </summary>
    public void ReApply()
    {
        if (!_isHidden) return;

        foreach (var hwnd in _taskbarHandles)
        {
            if (NativeMethods.IsWindowVisible(hwnd))
                NativeMethods.ShowWindow(hwnd, NativeConstants.SW_HIDE);
        }
    }

    public void Restore()
    {
        foreach (var hwnd in _taskbarHandles)
            NativeMethods.ShowWindow(hwnd, NativeConstants.SW_SHOW);

        _taskbarHandles.Clear();
        _isHidden = false;
    }

    public void Dispose() => Restore();
}
