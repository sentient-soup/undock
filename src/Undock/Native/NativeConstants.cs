namespace Undock.Native;

internal static class NativeConstants
{
    // Extended window styles
    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_LAYERED = 0x00080000;
    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_TOPMOST = 0x00000008;

    // SetLayeredWindowAttributes flags
    public const uint LWA_ALPHA = 0x02;

    // SetWindowPos flags
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_FRAMECHANGED = 0x0020;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint SWP_HIDEWINDOW = 0x0080;

    // ShowWindow commands
    public const int SW_HIDE = 0;
    public const int SW_SHOW = 5;

    // Hotkey modifiers
    public const uint MOD_WIN = 0x0008;
    public const uint MOD_NOREPEAT = 0x4000;

    // Virtual key codes
    public const uint VK_OEM_3 = 0xC0; // backtick/tilde key

    // Windows messages
    public const int WM_HOTKEY = 0x0312;

    // Shell hook events
    public const int HSHELL_WINDOWACTIVATED = 4;

    // Process power throttling (EcoQoS)
    public const int ProcessPowerThrottling = 4;
    public const uint PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1;
    public const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;

    // Battery flags
    public const byte AC_LINE_ONLINE = 1;
    public const byte BATTERY_FLAG_CHARGING = 8;
    public const byte BATTERY_FLAG_NO_BATTERY = 128;

    // WiFi
    public const uint WLAN_API_VERSION_2_0 = 2;
    public const int WLAN_INTF_OPCODE_CURRENT_CONNECTION = 7;

    // PrintWindow flags
    public const uint PW_RENDERFULLCONTENT = 0x00000002;

    // Work area
    public const uint SPI_GETWORKAREA = 0x0030;
    public const uint SPI_SETWORKAREA = 0x002F;
    public const uint SPIF_SENDCHANGE = 0x0002;

    // mouse_event flags
    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP = 0x0004;
    public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    public const uint MOUSEEVENTF_RIGHTUP = 0x0010;

    // DWM composition
    public const int WCA_ACCENT_POLICY = 19;
    public const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;
    public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    public const int DWMWCP_ROUND = 2;
    public const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    public const int DWM_SYSTEMBACKDROP_TYPE_ACRYLIC = 3;
}
