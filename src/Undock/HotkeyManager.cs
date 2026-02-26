using Undock.Native;

namespace Undock;

/// <summary>
/// Registers a global Win+` hotkey via RegisterHotKey.
/// Fully interrupt-driven — zero CPU cost while waiting.
/// </summary>
internal sealed class HotkeyManager : IDisposable
{
    private const int HOTKEY_ID = 0x0001;
    private readonly IntPtr _hwnd;
    private bool _registered;

    public event Action? HotkeyPressed;

    public HotkeyManager(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _registered = NativeMethods.RegisterHotKey(
            _hwnd, HOTKEY_ID,
            NativeConstants.MOD_WIN | NativeConstants.MOD_NOREPEAT,
            NativeConstants.VK_OEM_3);

        if (!_registered)
        {
            int err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            throw new InvalidOperationException(
                $"Failed to register Win+` hotkey (error {err}). " +
                "Another application may have registered the same combination.");
        }
    }

    /// <summary>
    /// Called from the host form's WndProc when WM_HOTKEY is received.
    /// </summary>
    public void HandleWmHotkey(int id)
    {
        if (id == HOTKEY_ID)
            HotkeyPressed?.Invoke();
    }

    public void Dispose()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_ID);
            _registered = false;
        }
    }
}
