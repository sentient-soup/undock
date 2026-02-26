using System.Net.NetworkInformation;

namespace Undock.SystemInfo;

internal readonly record struct NetworkStatus(
    bool HasEthernet,
    bool EthernetUp,
    bool HasWifi,
    bool WifiUp,
    string ActiveAdapter);

internal static class NetworkInfo
{
    public static NetworkStatus Query()
    {
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();

            bool hasEthernet = false, ethernetUp = false;
            bool hasWifi = false, wifiUp = false;
            string activeAdapter = "None";

            foreach (var nic in interfaces)
            {
                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;
                if (nic.Description.Contains("Virtual", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                    nic.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet)
                {
                    hasEthernet = true;
                    if (nic.OperationalStatus == OperationalStatus.Up)
                    {
                        ethernetUp = true;
                        activeAdapter = nic.Name;
                    }
                }
                else if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                {
                    hasWifi = true;
                    if (nic.OperationalStatus == OperationalStatus.Up)
                    {
                        wifiUp = true;
                        if (!ethernetUp) // prefer ethernet name
                            activeAdapter = nic.Name;
                    }
                }
            }

            return new NetworkStatus(hasEthernet, ethernetUp, hasWifi, wifiUp, activeAdapter);
        }
        catch
        {
            return new NetworkStatus(false, false, false, false, "Error");
        }
    }
}
