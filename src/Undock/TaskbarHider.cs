using System.Drawing;
using Undock.Native;

namespace Undock;

/// <summary>
/// Hides the Windows 11 taskbar by making it fully transparent and click-through.
/// Uses WS_EX_LAYERED (alpha=1) so XAML automation tree stays alive for tray icon
/// enumeration, plus WS_EX_TRANSPARENT so mouse input passes through.
/// Reclaims the taskbar's reserved screen space via SPI_SETWORKAREA.
/// </summary>
internal sealed class TaskbarHider : IDisposable
{
    private readonly List<(IntPtr hwnd, int originalExStyle)> _taskbars = new();
    private RECT _originalWorkArea;
    private bool _isHidden;
    private bool _workAreaSaved;

    public void Hide()
    {
        if (_isHidden) return;

        // Save original work area before modifying anything
        NativeMethods.SystemParametersInfo(
            NativeConstants.SPI_GETWORKAREA, 0, ref _originalWorkArea, 0);
        _workAreaSaved = true;

        // Primary taskbar
        var primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero)
            MakeTransparent(primary);

        // Secondary taskbars (one per additional monitor)
        IntPtr secondary = IntPtr.Zero;
        while (true)
        {
            secondary = NativeMethods.FindWindowEx(
                IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null);
            if (secondary == IntPtr.Zero) break;
            MakeTransparent(secondary);
        }

        // Reclaim taskbar space — expand work area to full screen bounds
        var screen = Screen.PrimaryScreen!.Bounds;
        var fullArea = new RECT
        {
            Left = screen.Left,
            Top = screen.Top,
            Right = screen.Right,
            Bottom = screen.Bottom
        };
        NativeMethods.SystemParametersInfo(
            NativeConstants.SPI_SETWORKAREA, 0, ref fullArea,
            NativeConstants.SPIF_SENDCHANGE);

        _isHidden = true;
    }

    private void MakeTransparent(IntPtr hwnd)
    {
        int exStyle = NativeMethods.GetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE);
        _taskbars.Add((hwnd, exStyle));

        // Add WS_EX_LAYERED + WS_EX_TRANSPARENT (transparent + click-through)
        NativeMethods.SetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE,
            exStyle | NativeConstants.WS_EX_LAYERED | NativeConstants.WS_EX_TRANSPARENT);

        // Alpha 1 = nearly invisible, but XAML automation tree stays alive
        NativeMethods.SetLayeredWindowAttributes(hwnd, 0, 1, NativeConstants.LWA_ALPHA);
    }

    /// <summary>
    /// Re-apply transparency if Windows reset the style.
    /// Called by ShellHookManager on shell events.
    /// </summary>
    public void ReApply()
    {
        if (!_isHidden) return;

        foreach (var (hwnd, _) in _taskbars)
        {
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE);
            int needed = NativeConstants.WS_EX_LAYERED | NativeConstants.WS_EX_TRANSPARENT;
            if ((exStyle & needed) != needed)
            {
                NativeMethods.SetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE,
                    exStyle | needed);
            }
            NativeMethods.SetLayeredWindowAttributes(hwnd, 0, 1, NativeConstants.LWA_ALPHA);
        }
    }

    /// <summary>
    /// Temporarily make the taskbar accept input for a click operation.
    /// Returns the primary taskbar handle (caller must call RestoreClickThrough after).
    /// </summary>
    public void SuspendClickThrough()
    {
        foreach (var (hwnd, _) in _taskbars)
        {
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE,
                exStyle & ~NativeConstants.WS_EX_TRANSPARENT);
        }
    }

    public void RestoreClickThrough()
    {
        foreach (var (hwnd, _) in _taskbars)
        {
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE,
                exStyle | NativeConstants.WS_EX_TRANSPARENT);
        }
    }

    public void Restore()
    {
        // Restore original extended styles
        foreach (var (hwnd, originalExStyle) in _taskbars)
        {
            NativeMethods.SetWindowLong(hwnd, NativeConstants.GWL_EXSTYLE, originalExStyle);
            NativeMethods.SetLayeredWindowAttributes(hwnd, 0, 255, NativeConstants.LWA_ALPHA);
        }

        // Restore original work area
        if (_workAreaSaved)
        {
            NativeMethods.SystemParametersInfo(
                NativeConstants.SPI_SETWORKAREA, 0, ref _originalWorkArea,
                NativeConstants.SPIF_SENDCHANGE);
        }

        _taskbars.Clear();
        _isHidden = false;
    }

    public void Dispose() => Restore();
}
