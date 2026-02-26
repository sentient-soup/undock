using System.Runtime.InteropServices;
using System.Text;
using Undock.Native;

namespace Undock.SystemInfo;

internal readonly record struct WifiStatus(
    string Ssid,
    int SignalQuality,
    bool IsConnected);

internal static class WifiInfo
{
    public static WifiStatus Query()
    {
        uint negotiatedVersion;
        IntPtr clientHandle;

        uint result = NativeMethods.WlanOpenHandle(
            NativeConstants.WLAN_API_VERSION_2_0, IntPtr.Zero,
            out negotiatedVersion, out clientHandle);
        if (result != 0)
            return new WifiStatus("N/A", 0, false);

        try
        {
            return QueryConnection(clientHandle);
        }
        finally
        {
            NativeMethods.WlanCloseHandle(clientHandle, IntPtr.Zero);
        }
    }

    private static WifiStatus QueryConnection(IntPtr clientHandle)
    {
        IntPtr interfaceListPtr;
        uint result = NativeMethods.WlanEnumInterfaces(
            clientHandle, IntPtr.Zero, out interfaceListPtr);
        if (result != 0)
            return new WifiStatus("N/A", 0, false);

        try
        {
            // WLAN_INTERFACE_INFO_LIST: uint dwNumberOfItems at offset 0, uint dwIndex at offset 4
            int count = Marshal.ReadInt32(interfaceListPtr, 0);
            if (count == 0)
                return new WifiStatus("No adapter", 0, false);

            // First WLAN_INTERFACE_INFO starts at offset 8
            // WLAN_INTERFACE_INFO: GUID InterfaceGuid (16 bytes),
            //   WCHAR strInterfaceDescription[256] (512 bytes), int isState (4 bytes)
            IntPtr firstInterface = interfaceListPtr + 8;
            byte[] guidBytes = new byte[16];
            Marshal.Copy(firstInterface, guidBytes, 0, 16);
            var interfaceGuid = new Guid(guidBytes);

            // Check interface state (offset 16 + 512 = 528)
            int isState = Marshal.ReadInt32(firstInterface, 528);
            // State 1 = connected
            if (isState != 1)
                return new WifiStatus("Disconnected", 0, false);

            return QueryCurrentConnection(clientHandle, ref interfaceGuid);
        }
        finally
        {
            NativeMethods.WlanFreeMemory(interfaceListPtr);
        }
    }

    private static WifiStatus QueryCurrentConnection(IntPtr clientHandle, ref Guid interfaceGuid)
    {
        uint dataSize;
        IntPtr dataPtr;
        uint result = NativeMethods.WlanQueryInterface(
            clientHandle, ref interfaceGuid,
            NativeConstants.WLAN_INTF_OPCODE_CURRENT_CONNECTION,
            IntPtr.Zero, out dataSize, out dataPtr, IntPtr.Zero);

        if (result != 0)
            return new WifiStatus("Disconnected", 0, false);

        try
        {
            var connAttrs = Marshal.PtrToStructure<WLAN_CONNECTION_ATTRIBUTES>(dataPtr);

            // Extract SSID
            string ssid = "Unknown";
            if (connAttrs.wlanAssociationAttributes.dot11Ssid.uSSIDLength > 0 &&
                connAttrs.wlanAssociationAttributes.dot11Ssid.ucSSID != null)
            {
                ssid = Encoding.UTF8.GetString(
                    connAttrs.wlanAssociationAttributes.dot11Ssid.ucSSID,
                    0,
                    (int)connAttrs.wlanAssociationAttributes.dot11Ssid.uSSIDLength);
            }

            int signalQuality = (int)connAttrs.wlanAssociationAttributes.wlanSignalQuality;

            return new WifiStatus(ssid, signalQuality, true);
        }
        finally
        {
            NativeMethods.WlanFreeMemory(dataPtr);
        }
    }
}
