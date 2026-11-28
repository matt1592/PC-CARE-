using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PCCare
{
    internal static class NvmeHealthReader
    {
        private const uint IoctlStorageQueryProperty = 0x002D1400;
        private const uint StorageAdapterProtocolSpecificProperty = 49;
        private const uint ProtocolTypeNvme = 3;
        private const uint NvmeDataTypeLogPage = 2;
        private const uint NvmeSmartHealthPage = 2;
        private const int PropertyHeader = 8;
        private const int ProtocolHeader = 40;
        private const int DescriptorSize = PropertyHeader + ProtocolHeader;
        private const int LogSize = 512;

        internal static bool TryRead(uint diskNumber, SmartDisk disk)
        {
            string device = @"\\.\PhysicalDrive" + diskNumber.ToString(CultureInfo.InvariantCulture);
            // No disk data access is requested. The handle is used only for the property query below.
            using (SafeFileHandle handle = CreateFile(device, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (handle.IsInvalid)
                    return false;

                var request = new byte[DescriptorSize + LogSize];
                var response = new byte[request.Length];
                WriteField(request, 0, StorageAdapterProtocolSpecificProperty);
                WriteField(request, PropertyHeader, ProtocolTypeNvme);
                WriteField(request, PropertyHeader + 4, NvmeDataTypeLogPage);
                WriteField(request, PropertyHeader + 8, NvmeSmartHealthPage);
                WriteField(request, PropertyHeader + 16, ProtocolHeader);
                WriteField(request, PropertyHeader + 20, LogSize);
                if (!DeviceIoControl(handle, IoctlStorageQueryProperty, request, (uint)request.Length,
                    response, (uint)response.Length, out uint returned, IntPtr.Zero))
                {
                    return false;
                }

                if (returned < DescriptorSize + LogSize || returned > response.Length ||
                    BitConverter.ToUInt32(response, 0) != DescriptorSize ||
                    BitConverter.ToUInt32(response, 4) != DescriptorSize ||
                    BitConverter.ToUInt32(response, PropertyHeader) != ProtocolTypeNvme ||
                    BitConverter.ToUInt32(response, PropertyHeader + 4) != NvmeDataTypeLogPage)
                {
                    return false;
                }

                uint offset = BitConverter.ToUInt32(response, PropertyHeader + 16);
                uint length = BitConverter.ToUInt32(response, PropertyHeader + 20);
                if (offset < ProtocolHeader || offset > returned - PropertyHeader - LogSize ||
                    length < LogSize || length > returned - PropertyHeader - offset)
                {
                    return false;
                }

                // NVME_HEALTH_INFO_LOG stores temperature in Kelvin and uses 16-byte little-endian counters.
                int start = PropertyHeader + (int)offset;
                ushort kelvin = BitConverter.ToUInt16(response, start + 1);
                disk.Temperature = kelvin > 0 ? kelvin - 273 : (int?)null;
                disk.Wear = response[start + 5];
                disk.PowerOnHours = ReadCounter(response, start + 128);
                disk.NvmeMediaErrors = ReadCounter(response, start + 160);
                disk.NvmeErrorLogEntries = ReadCounter(response, start + 176);
                disk.NvmeCriticalWarning = response[start];
                disk.CounterStatus = "NVMe SMART 상태 로그";
                return true;
            }
        }

        private static void WriteField(byte[] buffer, int offset, uint value)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(value), 0, buffer, offset, sizeof(uint));
        }

        private static ulong? ReadCounter(byte[] buffer, int offset)
        {
            if (BitConverter.ToUInt64(buffer, offset + sizeof(ulong)) != 0)
                return null;
            return BitConverter.ToUInt64(buffer, offset);
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint desiredAccess, uint shareMode,
            IntPtr security, uint creationDisposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle device, uint controlCode,
            byte[] input, uint inputLength, [Out] byte[] output, uint outputLength, out uint returned, IntPtr overlapped);
    }
}
