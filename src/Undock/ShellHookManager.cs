using Undock.Native;

namespace Undock;

/// <summary>
/// Receives shell events via RegisterShellHookWindow to detect when
/// Windows might have reset the taskbar styles (e.g., display change,
/// Explorer restart). Re-applies transparency on each window activation.
/// Fully event-driven — zero CPU cost between events.
/// </summary>
internal sealed class ShellHookManager : IDisposable
{
    private readonly IntPtr _hwnd;
    private readonly TaskbarHider _taskbarHider;
    private readonly uint _shellHookMsgId;
    private bool _registered;

    public ShellHookManager(IntPtr hwnd, TaskbarHider taskbarHider)
    {
        _hwnd = hwnd;
        _taskbarHider = taskbarHider;

        _shellHookMsgId = NativeMethods.RegisterWindowMessage("SHELLHOOK");
        _registered = NativeMethods.RegisterShellHookWindow(_hwnd);
    }

    public uint ShellHookMessageId => _shellHookMsgId;

    /// <summary>
    /// Called from the host form's WndProc for the registered shell hook message.
    /// </summary>
    public void HandleShellHook(IntPtr wParam, IntPtr lParam)
    {
        int code = wParam.ToInt32() & 0x7FFF; // mask off HSHELL_HIGHBIT

        if (code == NativeConstants.HSHELL_WINDOWACTIVATED)
        {
            // A window was activated — re-check that taskbar is still transparent.
            // This catches Explorer restarts and display change events.
            _taskbarHider.ReApply();
        }
    }

    public void Dispose()
    {
        if (_registered)
        {
            NativeMethods.DeregisterShellHookWindow(_hwnd);
            _registered = false;
        }
    }
}
