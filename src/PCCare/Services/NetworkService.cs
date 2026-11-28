using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace PCCare
{
    public sealed class NetworkItem
    {
        public string Name { get; set; }
        public string Kind { get; set; }
        public string Status { get; set; }
        public string IPv4 { get; set; }
        public string IPv6 { get; set; }
        public long? Speed { get; set; }
        public long? Sent { get; set; }
        public long? Received { get; set; }
    }

    public sealed class NetworkService
    {
        public List<NetworkItem> Read()
        {
            var result = new List<NetworkItem>();
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                var row = new NetworkItem
                {
                    Name = adapter.Name,
                    Kind = Kind(adapter.NetworkInterfaceType),
                    Status = adapter.OperationalStatus == OperationalStatus.Up ? "연결됨" : adapter.OperationalStatus.ToString(),
                    IPv4 = "조회 불가",
                    IPv6 = "조회 불가"
                };
                try
                {
                    var addresses = adapter.GetIPProperties().UnicastAddresses;
                    row.IPv4 = AddressList(addresses, AddressFamily.InterNetwork);
                    row.IPv6 = AddressList(addresses, AddressFamily.InterNetworkV6);
                    long speed = adapter.Speed;
                    if (speed > 0)
                        row.Speed = speed;
                }
                catch (NetworkInformationException) { }

                try
                {
                    IPInterfaceStatistics statistics = adapter.GetIPStatistics();
                    row.Sent = statistics.BytesSent;
                    row.Received = statistics.BytesReceived;
                }
                catch (NetworkInformationException) { }

                result.Add(row);
            }

            return result.OrderBy(row => row.Name).ToList();
        }

        private static string AddressList(UnicastIPAddressInformationCollection addresses, AddressFamily family)
        {
            string text = string.Join(", ", addresses.Where(a => a.Address.AddressFamily == family).Select(a => a.Address.ToString()));
            return string.IsNullOrEmpty(text) ? "주소 없음" : text;
        }

        private static string Kind(NetworkInterfaceType type)
        {
            switch (type)
            {
                case NetworkInterfaceType.Wireless80211: return "무선 · Wi‑Fi";
                case NetworkInterfaceType.Ethernet:
                case NetworkInterfaceType.Ethernet3Megabit:
                case NetworkInterfaceType.FastEthernetFx:
                case NetworkInterfaceType.FastEthernetT:
                case NetworkInterfaceType.GigabitEthernet: return "이더넷 · 유선/가상";
                case NetworkInterfaceType.Loopback: return "루프백";
                case NetworkInterfaceType.Tunnel: return "터널";
                default: return type.ToString();
            }
        }
    }
}
