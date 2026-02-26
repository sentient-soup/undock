using Undock.Native;

namespace Undock.SystemInfo;

internal readonly record struct BatteryStatus(
    int Percent,
    bool IsCharging,
    bool IsOnAC,
    bool HasBattery);

internal static class BatteryInfo
{
    public static BatteryStatus Query()
    {
        if (!NativeMethods.GetSystemPowerStatus(out var status))
            return new BatteryStatus(-1, false, false, false);

        bool hasBattery = (status.BatteryFlag & NativeConstants.BATTERY_FLAG_NO_BATTERY) == 0;
        bool isCharging = (status.BatteryFlag & NativeConstants.BATTERY_FLAG_CHARGING) != 0;
        bool isOnAC = status.ACLineStatus == NativeConstants.AC_LINE_ONLINE;
        int percent = status.BatteryLifePercent <= 100
            ? status.BatteryLifePercent
            : -1; // 255 = unknown

        return new BatteryStatus(percent, isCharging, isOnAC, hasBattery);
    }
}
