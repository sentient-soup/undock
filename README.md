# Undock

A lightweight Windows 11 overlay that replaces the taskbar with a keyboard-activated dock. Press **Win+`** to summon a multi-panel overlay with app search, system status, media controls, and tray icons — then dismiss it just as fast.

![Windows 11](https://img.shields.io/badge/Windows_11-0078D6?style=flat&logo=windows11&logoColor=white)
![.NET 8](https://img.shields.io/badge/.NET_8-512BD4?style=flat&logo=dotnet&logoColor=white)

## What It Does

Undock hides the Windows 11 taskbar and provides a centered overlay with five panels:

- **Top Bar** — Clock, current media with playback controls, battery status, power menu (sleep/restart/shutdown)
- **Devices** — Bluetooth toggle, network status, USB devices with safe eject
- **Search** — Fast app launcher with fuzzy search, icons, and keyboard navigation
- **Notifications** — Placeholder (coming soon)
- **System Tray** — Mirrors notification area icons with tooltip and click support

The taskbar is made transparent and click-through while Undock is running. Screen space is fully reclaimed — maximized windows use the entire display.

## Build & Run

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or later).

```
dotnet build src/Undock/Undock.csproj
dotnet run --project src/Undock/Undock.csproj
```

To publish as a single self-contained exe:

```
dotnet publish src/Undock/Undock.csproj -c Release
```

## Usage

| Action | Effect |
|--------|--------|
| **Win+`** | Toggle overlay |
| **Type** | Search installed apps |
| **Up/Down/Enter** | Navigate and launch apps |
| **Esc** | Dismiss overlay |
| **Click tray icon** | Activate app (left) or context menu (right) |

## Project Structure

```
src/Undock/
  Program.cs                    Entry point, hidden host form, hotkey registration
  TaskbarHider.cs               Makes taskbar transparent + click-through
  HotkeyManager.cs              Global Win+` hotkey (interrupt-driven, zero idle CPU)
  ShellHookManager.cs           Re-applies taskbar hiding after shell events

  Overlay/
    BasePanel.cs                Base class — DWM dark mode, rounded corners, paint loop
    OverlayManager.cs           Layout, atomic show/hide via DeferWindowPos
    TopBarPanel.cs              Clock, media controls, battery, power menu
    DevicePanel.cs              Bluetooth, network, USB
    SearchPanel.cs              App search and launch
    NotificationsPanel.cs       Placeholder
    TrayPanel.cs                System tray icon mirror

  SystemInfo/
    AppLauncher.cs              Shell app enumeration + launch via COM
    BatteryInfo.cs              GetSystemPowerStatus wrapper
    BluetoothInfo.cs            Windows.Devices.Radios toggle
    MediaInfo.cs                GlobalSystemMediaTransportControls
    NetworkInfo.cs              Ethernet / WiFi status
    UsbInfo.cs                  SetupAPI enumeration + safe eject
    TrayIconInfo.cs             UIAutomation + PrintWindow icon capture

  Native/
    NativeMethods.cs            P/Invoke declarations
    NativeConstants.cs          Win32 constants
```

## How It Works

- **Taskbar hiding**: `WS_EX_LAYERED` (alpha=1) + `WS_EX_TRANSPARENT` keeps the taskbar alive for UIAutomation queries while making it invisible and click-through. `SPI_SETWORKAREA` reclaims the screen space.
- **Hotkey**: `RegisterHotKey` with `MOD_WIN | MOD_NOREPEAT` — pure message-pump driven, no polling.
- **Tray icons**: Windows 11 replaced `ToolbarWindow32` with XAML. We use `System.Windows.Automation` to enumerate `NotifyItemIcon` / `SystemTrayIcon` elements, and `PrintWindow` to capture their rendered appearance.
- **App launch**: COM `IApplicationActivationManager` for Store apps, `ShellExecute` for desktop apps.
- **Power efficiency**: EcoQoS enabled at startup to minimize background CPU/power usage.

## Requirements

- Windows 11 (build 19041+)
- .NET 8 runtime (bundled when published self-contained)

## License

Private / not yet licensed.
