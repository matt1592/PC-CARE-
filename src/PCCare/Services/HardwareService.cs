using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PCCare
{
    public sealed class HardwareItem
    {
        public string Category { get; set; }
        public string Name { get; set; }
        public string Details { get; set; }
    }

    public sealed class HardwareService
    {
        public List<HardwareItem> Read()
        {
            var items = new List<HardwareItem>();
            var graphics = ReadGraphicsMemory();
            var nvidia = NvidiaMemory.Read();
            Query(items, "CPU", "Win32_Processor", "Name,NumberOfCores,NumberOfLogicalProcessors",
                m => Item("CPU", Value(m["Name"]), "코어 " + Value(m["NumberOfCores"]) + " / 논리 프로세서 " + Value(m["NumberOfLogicalProcessors"])));
            Query(items, "GPU", "Win32_VideoController", "Name,PNPDeviceID", m =>
            {
                string name = Value(m["Name"]);
                string category = DisplayAdapterCategory(Convert.ToString(m["PNPDeviceID"]));
                if (category != "GPU")
                    return Item(category, name, "가상 디스플레이 어댑터 (물리 그래픽 메모리 해당 없음)");
                var matches = graphics.Where(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
                ulong? dedicated = matches.Count == 1 ? (ulong?)matches[0].Dedicated : null;
                ulong? shared = matches.Count == 1 ? (ulong?)matches[0].Shared : null;
                if (!dedicated.HasValue && nvidia.TryGetValue(name, out ulong driverMemory))
                    dedicated = driverMemory;
                return Item("GPU", name, GraphicsMemoryText(dedicated, shared));
            });
            ResourceSample sample = new PerformanceService().Read();
            items.Add(Item("RAM", "전체 물리 메모리", Bytes(sample.TotalMemory)));
            Query(items, "RAM 모듈", "Win32_PhysicalMemory", "DeviceLocator,BankLabel,Manufacturer,PartNumber,Capacity,ConfiguredClockSpeed",
                m => Item("RAM 모듈", MemorySlotName(Convert.ToString(m["DeviceLocator"]), Convert.ToString(m["BankLabel"])),
                    MemoryProductText(Convert.ToString(m["Manufacturer"]), Convert.ToString(m["PartNumber"])) + " / " +
                    Bytes(ToBytes(m["Capacity"])) + " / 설정 속도 " + Value(m["ConfiguredClockSpeed"]) + " MT/s"));
            Query(items, "메인보드", "Win32_BaseBoard", "Manufacturer,Product",
                m => Item("메인보드", Value(m["Product"]), Value(m["Manufacturer"])));
            Query(items, "저장장치", "Win32_DiskDrive", "Model,Size",
                m => Item("저장장치", Value(m["Model"]), Bytes(ToBytes(m["Size"]))));
            Query(items, "운영체제", "Win32_OperatingSystem", "Caption,Version,BuildNumber,OSArchitecture",
                m => Item("운영체제", Value(m["Caption"]), Value(m["OSArchitecture"]) + " / " + Value(m["Version"]) + " / 빌드 " + Value(m["BuildNumber"])));
            return items;
        }

        private static void Query(List<HardwareItem> items, string category, string className, string properties,
            Func<ManagementBaseObject, HardwareItem> convert)
        {
            int startCount = items.Count;
            try
            {
                var options = new EnumerationOptions { Timeout = TimeSpan.FromSeconds(4), Rewindable = false };
                using (var searcher = new ManagementObjectSearcher(new ManagementScope(@"root\cimv2"),
                    new ObjectQuery("SELECT " + properties + " FROM " + className), options))
                using (var rows = searcher.Get())
                    foreach (ManagementBaseObject row in rows)
                        using (row)
                            items.Add(convert(row));
            }
            catch (Exception ex) when (ex is ManagementException || ex is UnauthorizedAccessException || ex is COMException)
            {
                items.Add(Item(category, "조회 불가", "Windows 하드웨어 정보에 접근하지 못했습니다."));
            }

            if (startCount == items.Count)
                items.Add(Item(category, "조회 불가", "Windows가 정보를 제공하지 않았습니다."));
        }

        private static HardwareItem Item(string category, string name, string details) =>
            new HardwareItem { Category = category, Name = name, Details = details };

        private static string Value(object value) =>
            string.IsNullOrWhiteSpace(Convert.ToString(value)) ? "조회 불가" : Convert.ToString(value).Trim();

        private static ulong? ToBytes(object value) =>
            ulong.TryParse(Convert.ToString(value), out ulong count) && count > 0 ? (ulong?)count : null;

        public static string Bytes(ulong? value)
        {
            if (!value.HasValue)
                return "조회 불가";
            return value >= (1UL << 40) ? $"{value / (double)(1UL << 40):N2} TiB"
                : $"{value / (double)(1UL << 30):N2} GiB";
        }

        // Root-enumerated adapters (e.g. Parsec Virtual Display Adapter) are software devices, not GPUs.
        public static string DisplayAdapterCategory(string pnpDeviceId) =>
            pnpDeviceId != null && pnpDeviceId.StartsWith(@"ROOT\", StringComparison.OrdinalIgnoreCase)
                ? "가상 디스플레이" : "GPU";

        // Neither field is unique on every PC: some report "BANK 0" for all modules, others repeat
        // the DeviceLocator ("DIMM 1") on each channel. Both are shown when they differ.
        public static string MemorySlotName(string deviceLocator, string bankLabel)
        {
            string locator = (deviceLocator ?? string.Empty).Trim();
            string bank = (bankLabel ?? string.Empty).Trim();
            if (locator.Length == 0)
                return Value(bank);
            return bank.Length == 0 || string.Equals(locator, bank, StringComparison.OrdinalIgnoreCase)
                ? locator : locator + " · " + bank;
        }

        // Some firmware reports a numeric manufacturer ID (JEDEC) instead of a name. The code is shown
        // as reported and labelled; no vendor name is inferred from it or from the part number.
        public static string MemoryProductText(string manufacturer, string partNumber)
        {
            string maker = Value(manufacturer);
            string part = Value(partNumber);
            return Regex.IsMatch(maker, @"^(0x[0-9A-F]+|(?=[A-F]*[0-9])[0-9A-F]{4,})$", RegexOptions.IgnoreCase)
                ? "제조사 코드 " + maker + " (이름 미제공) / 부품 번호 " + part
                : maker + " " + part;
        }

        // Dedicated VRAM and the shared-memory limit are different quantities; the shared value is an
        // upper bound the driver may borrow from system RAM, not current usage.
        public static string GraphicsMemoryText(ulong? dedicated, ulong? shared)
        {
            // A zero dedicated value is only read as "shared memory" when the driver also reports a shared pool.
            string text = !dedicated.HasValue ? "전용 그래픽 메모리 조회 불가"
                : dedicated.Value == 0 && shared.GetValueOrDefault() > 0 ? "전용 그래픽 메모리 없음(시스템 메모리 공유)"
                : dedicated.Value == 0 ? "전용 그래픽 메모리 0 B 보고(드라이버 제공 정보 없음)"
                : "전용 그래픽 메모리 " + Bytes(dedicated);
            if (shared.HasValue && shared.Value > 0)
                text += " / 공유 가능 한도 " + Bytes(shared) + " (사용량 아님)";
            return text;
        }

        // DXGI exposes a pointer-sized memory field. WMI AdapterRAM is limited to 32 bits.
        private static List<GraphicsMemory> ReadGraphicsMemory()
        {
            var result = new List<GraphicsMemory>();
            Guid iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            if (CreateDXGIFactory1(ref iid, out IDxgiFactory factory) < 0 || factory == null)
                return result;

            try
            {
                for (uint index = 0; index < 64; index++)
                {
                    if (factory.EnumAdapters1(index, out IDxgiAdapter adapter) < 0 || adapter == null)
                        break;
                    try
                    {
                        if (adapter.GetDesc1(out AdapterDescription description) >= 0 && (description.Flags & 2) == 0)
                            result.Add(new GraphicsMemory
                            {
                                Name = description.Description.Trim(),
                                Dedicated = description.DedicatedVideoMemory.ToUInt64(),
                                Shared = description.SharedSystemMemory.ToUInt64()
                            });
                    }
                    finally { Marshal.ReleaseComObject(adapter); }
                }
            }
            finally { Marshal.ReleaseComObject(factory); }

            return result;
        }

        private sealed class GraphicsMemory
        {
            public string Name;
            public ulong Dedicated;
            public ulong Shared;
        }

        [DllImport("dxgi.dll", ExactSpelling = true)]
        private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IDxgiFactory factory);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct AdapterDescription
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public uint VendorId, DeviceId, SubsystemId, Revision;
            public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
            public uint LuidLow;
            public int LuidHigh;
            public uint Flags;
        }

        // Unused members reserve their native COM vtable slots.
        [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDxgiFactory
        {
            void SetPrivateData();
            void SetPrivateDataInterface();
            void GetPrivateData();
            void GetParent();
            void EnumAdapters();
            void MakeWindowAssociation();
            void GetWindowAssociation();
            void CreateSwapChain();
            void CreateSoftwareAdapter();
            [PreserveSig] int EnumAdapters1(uint index, [MarshalAs(UnmanagedType.Interface)] out IDxgiAdapter adapter);
        }

        [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IDxgiAdapter
        {
            void SetPrivateData();
            void SetPrivateDataInterface();
            void GetPrivateData();
            void GetParent();
            void EnumOutputs();
            void GetDesc();
            void CheckInterfaceSupport();
            [PreserveSig] int GetDesc1(out AdapterDescription description);
        }
    }
}
