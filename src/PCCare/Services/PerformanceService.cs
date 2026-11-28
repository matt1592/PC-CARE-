using System;
using System.Runtime.InteropServices;

namespace PCCare
{
    public sealed class ResourceSample
    {
        public double? CpuPercent { get; set; }
        public bool HasCpuBaseline { get; set; }
        public ulong? TotalMemory { get; set; }
        public ulong? AvailableMemory { get; set; }
        public ulong? UsedMemory => TotalMemory - AvailableMemory;
        public double? MemoryPercent => TotalMemory > 0 ? (double?) (100d * UsedMemory / TotalMemory) : null;
    }

    public sealed class PerformanceService
    {
        private ulong? lastTotal;
        private ulong lastIdle;

        public ResourceSample Read()
        {
            var result = new ResourceSample();
            if (GetSystemTimes(out ulong idle, out ulong kernel, out ulong user))
            {
                ulong total = kernel + user;
                if (lastTotal.HasValue && total > lastTotal.Value && idle >= lastIdle)
                {
                    ulong elapsed = total - lastTotal.Value;
                    ulong idleElapsed = idle - lastIdle;
                    if (idleElapsed <= elapsed)
                        result.CpuPercent = 100d * (elapsed - idleElapsed) / elapsed;
                }

                lastTotal = total;
                lastIdle = idle;
                result.HasCpuBaseline = true;
            }
            else
            {
                lastTotal = null;
            }

            var memory = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            if (GlobalMemoryStatusEx(ref memory) && memory.TotalPhysical > 0 && memory.AvailablePhysical <= memory.TotalPhysical)
            {
                result.TotalMemory = memory.TotalPhysical;
                result.AvailableMemory = memory.AvailablePhysical;
            }

            return result;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhysical;
            public ulong AvailablePhysical;
            public ulong TotalPageFile;
            public ulong AvailablePageFile;
            public ulong TotalVirtual;
            public ulong AvailableVirtual;
            public ulong AvailableExtendedVirtual;
        }
    }
}
