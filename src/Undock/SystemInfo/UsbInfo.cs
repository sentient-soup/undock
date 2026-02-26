using System.Runtime.InteropServices;
using System.Text;

namespace Undock.SystemInfo;

internal sealed class UsbDevice
{
    public string Name { get; init; } = "";
    public string DeviceInstanceId { get; init; } = "";
}

internal static class UsbInfo
{
    // SetupAPI GUIDs and constants
    private static readonly Guid GUID_DEVCLASS_USB = new("36fc9e60-c465-11cf-8056-444553540000");

    private const int DIGCF_PRESENT = 0x00000002;
    private const int SPDRP_FRIENDLYNAME = 0x0000000C;
    private const int SPDRP_DEVICEDESC = 0x00000000;
    private const int CR_SUCCESS = 0;
    private const int ERROR_NO_MORE_ITEMS = 259;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevs(
        ref Guid classGuid, string? enumerator, IntPtr hwndParent, int flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiEnumDeviceInfo(
        IntPtr deviceInfoSet, uint memberIndex, ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceRegistryProperty(
        IntPtr deviceInfoSet, ref SP_DEVINFO_DATA deviceInfoData,
        int property, out uint propertyRegDataType,
        StringBuilder propertyBuffer, uint propertyBufferSize, out uint requiredSize);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiGetDeviceInstanceId(
        IntPtr deviceInfoSet, ref SP_DEVINFO_DATA deviceInfoData,
        StringBuilder deviceInstanceId, uint deviceInstanceIdSize, out uint requiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNode(
        out uint pdnDevInst, string pDeviceID, uint ulFlags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Request_Device_Eject(
        uint dnDevInst, out int pVetoType, StringBuilder pszVetoName, uint ulNameLength, uint ulFlags);

    public static List<UsbDevice> Query()
    {
        var devices = new List<UsbDevice>();

        try
        {
            var guid = GUID_DEVCLASS_USB;
            IntPtr devs = SetupDiGetClassDevs(ref guid, null, IntPtr.Zero, DIGCF_PRESENT);
            if (devs == IntPtr.Zero || devs == new IntPtr(-1))
                return devices;

            try
            {
                var devInfo = new SP_DEVINFO_DATA();
                devInfo.cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>();

                for (uint i = 0; ; i++)
                {
                    if (!SetupDiEnumDeviceInfo(devs, i, ref devInfo))
                    {
                        if (Marshal.GetLastWin32Error() == ERROR_NO_MORE_ITEMS)
                            break;
                        continue;
                    }

                    // Try friendly name first, fall back to description
                    string name = GetDeviceProperty(devs, ref devInfo, SPDRP_FRIENDLYNAME)
                                  ?? GetDeviceProperty(devs, ref devInfo, SPDRP_DEVICEDESC)
                                  ?? "Unknown USB Device";

                    // Skip generic hub/controller entries
                    if (name.Contains("Hub", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Host Controller", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string instanceId = GetDeviceInstanceId(devs, ref devInfo) ?? "";

                    devices.Add(new UsbDevice { Name = name, DeviceInstanceId = instanceId });
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(devs);
            }
        }
        catch
        {
            // Best effort
        }

        return devices;
    }

    public static bool Eject(string deviceInstanceId)
    {
        try
        {
            if (CM_Locate_DevNode(out uint devInst, deviceInstanceId, 0) != CR_SUCCESS)
                return false;

            var vetoName = new StringBuilder(260);
            int result = CM_Request_Device_Eject(devInst, out _, vetoName, 260, 0);
            return result == CR_SUCCESS;
        }
        catch
        {
            return false;
        }
    }

    private static string? GetDeviceProperty(IntPtr devs, ref SP_DEVINFO_DATA devInfo, int property)
    {
        var sb = new StringBuilder(256);
        if (SetupDiGetDeviceRegistryProperty(devs, ref devInfo, property, out _, sb, 256, out _))
            return sb.ToString();
        return null;
    }

    private static string? GetDeviceInstanceId(IntPtr devs, ref SP_DEVINFO_DATA devInfo)
    {
        var sb = new StringBuilder(256);
        if (SetupDiGetDeviceInstanceId(devs, ref devInfo, sb, 256, out _))
            return sb.ToString();
        return null;
    }
}
