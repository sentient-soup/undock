using Windows.Devices.Radios;

namespace Undock.SystemInfo;

internal readonly record struct BluetoothStatus(
    bool IsAvailable,
    bool IsOn);

internal static class BluetoothInfo
{
    public static BluetoothStatus Query()
    {
        try
        {
            var radios = Radio.GetRadiosAsync().AsTask().GetAwaiter().GetResult();
            var bt = radios.FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
            if (bt == null)
                return new BluetoothStatus(false, false);

            return new BluetoothStatus(true, bt.State == RadioState.On);
        }
        catch
        {
            return new BluetoothStatus(false, false);
        }
    }

    public static async Task<bool> ToggleAsync()
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            var bt = radios.FirstOrDefault(r => r.Kind == RadioKind.Bluetooth);
            if (bt == null) return false;

            var newState = bt.State == RadioState.On ? RadioState.Off : RadioState.On;
            var result = await bt.SetStateAsync(newState);
            return result == RadioAccessStatus.Allowed;
        }
        catch
        {
            return false;
        }
    }
}
