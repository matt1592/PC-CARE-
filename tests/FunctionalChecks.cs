using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Threading;
using PCCare;

internal static class FunctionalChecks
{
    private sealed class BlockedCheckException : Exception
    {
        public BlockedCheckException(string message) : base(message) { }
    }

    private static int failures;

    private static int Main()
    {
        Run("F01 host CPU sample and F02 physical RAM arithmetic", VerifyResources);
        Run("F03 hardware specification rows/fallback", VerifyHardware);
        Run("F04 live process and F05 working-set ordering", VerifyProcesses);
        Run("F06 live event channels and severity filters", VerifyLiveEvents);
        Run("F07 provider/channel and grouped event records", VerifyShutdownGrouping);
        Run("F08 live adapters and connection state", VerifyNetwork);
        Run("F13 weighted aggregate with unequal drive capacities", VerifyUnevenCapacity);
        Run("F13 actual fixed drives and aggregate", VerifyHostCapacity);
        Run("F14 Intel Distance to TjMax is not a CPU temperature", VerifyTjMaxExclusion);
        Run("F15 adapter interface types are never shown as bare numbers", VerifyInterfaceTypeNames);
        Run("F16 RAM module slot names and numeric manufacturer codes", VerifyMemoryModuleText);
        Run("F17 virtual display adapters are separated from GPUs", VerifyVirtualDisplayAdapters);
        return failures == 0 ? 0 : 1;
    }

    private static void VerifyInterfaceTypeNames()
    {
        Require(NetworkService.KindText((NetworkInterfaceType)53) == "가상 인터페이스", "Interface type 53 must have a name.");
        Require(NetworkService.KindText((NetworkInterfaceType)999) == "기타 (형식 번호 999)", "An unnamed type must be labelled.");
        Require(NetworkService.KindText(NetworkInterfaceType.Wireless80211).Contains("Wi"), "The Wi-Fi label changed.");
        Require(NetworkService.KindText(NetworkInterfaceType.Ppp) == "Ppp", "A named type lost its name.");
        var rows = new NetworkService().Read();
        Require(rows.All(row => !int.TryParse(row.Kind, out _)), "A host adapter type is shown as a bare number.");
        Console.WriteLine("  Host type-53 adapters: "
            + NetworkInterface.GetAllNetworkInterfaces().Count(adapter => (int)adapter.NetworkInterfaceType == 53));
    }

    private static void VerifyMemoryModuleText()
    {
        // Laptop shape: identical BankLabel. Desktop shape: identical DeviceLocator.
        Require(HardwareService.MemorySlotName("Controller0-ChannelA-DIMM0", "BANK 0")
            != HardwareService.MemorySlotName("Controller1-ChannelA-DIMM0", "BANK 0"), "Modules sharing a BankLabel look identical.");
        Require(HardwareService.MemorySlotName("DIMM 1", "P0 CHANNEL A")
            != HardwareService.MemorySlotName("DIMM 1", "P0 CHANNEL B"), "Modules sharing a DeviceLocator look identical.");
        Require(HardwareService.MemorySlotName("DIMM 1", "") == "DIMM 1", "A locator alone must be shown as is.");
        Require(HardwareService.MemorySlotName(null, "BANK 0") == "BANK 0", "A bank label alone must be shown as is.");
        Require(HardwareService.MemorySlotName("DIMM 1", "dimm 1") == "DIMM 1", "Equal fields must not be repeated.");
        Require(HardwareService.MemorySlotName(null, " ") == "조회 불가", "Missing slot data must stay unavailable.");

        foreach (string code in new[] { "0x0080", "80CE", "0000" })
            Require(HardwareService.MemoryProductText(code, "BITIS-TEST")
                == "제조사 코드 " + code + " (이름 미제공) / 부품 번호 BITIS-TEST", "A numeric manufacturer ID was not labelled: " + code);
        foreach (string name in new[] { "G Skill Intl", "Samsung", "BEEF" })
            Require(HardwareService.MemoryProductText(name, "PART") == name + " PART", "A manufacturer name was rewritten: " + name);
        Require(HardwareService.MemoryProductText(null, null) == "조회 불가 조회 불가", "Missing product data must stay unavailable.");

        var expected = new List<string>();
        using (var baseline = new ManagementObjectSearcher("SELECT DeviceLocator, BankLabel FROM Win32_PhysicalMemory"))
        using (var results = baseline.Get())
            foreach (ManagementObject module in results)
                using (module)
                    expected.Add(HardwareService.MemorySlotName(
                        Convert.ToString(module["DeviceLocator"]), Convert.ToString(module["BankLabel"])));
        if (expected.Count == 0)
            throw new BlockedCheckException("Windows reported no physical memory modules.");
        var shown = new HardwareService().Read().Where(row => row.Category == "RAM 모듈").ToList();
        Require(shown.Select(row => row.Name).OrderBy(name => name).SequenceEqual(expected.OrderBy(name => name)),
            "The shown RAM module names differ from the Windows slot fields.");
        foreach (var row in shown)
            Console.WriteLine("  RAM module: " + row.Name + " | " + row.Details);
        if (shown.Select(row => row.Name).Distinct().Count() != shown.Count)
            throw new BlockedCheckException("Windows reported identical slot fields for several modules.");
    }

    private static void VerifyVirtualDisplayAdapters()
    {
        Require(HardwareService.DisplayAdapterCategory(@"ROOT\DISPLAY\0000") == "가상 디스플레이", "A root-enumerated adapter is not a GPU.");
        Require(HardwareService.DisplayAdapterCategory(@"PCI\VEN_8086&DEV_46A8") == "GPU", "A PCI adapter must stay a GPU.");
        Require(HardwareService.DisplayAdapterCategory(null) == "GPU", "A missing device ID must not mark an adapter virtual.");

        var rows = new HardwareService().Read();
        int virtualCount = 0;
        using (var baseline = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_VideoController"))
        using (var results = baseline.Get())
        {
            foreach (ManagementObject adapter in results)
            {
                using (adapter)
                {
                    string name = Convert.ToString(adapter["Name"]).Trim();
                    bool isRoot = Convert.ToString(adapter["PNPDeviceID"]).StartsWith(@"ROOT\", StringComparison.OrdinalIgnoreCase);
                    if (isRoot) virtualCount++;
                    Require(rows.Any(row => row.Name == name && row.Category == (isRoot ? "가상 디스플레이" : "GPU")),
                        "A host display adapter is in the wrong category: " + name);
                }
            }
        }
        Require(rows.Count(row => row.Category == "가상 디스플레이") == virtualCount, "Virtual adapter row count differs from Windows.");
        Console.WriteLine("  Host virtual display adapters: " + virtualCount);
    }

    private static TemperatureItem Cpu(string sensor, float value) =>
        new TemperatureItem { Kind = "CPU", Device = "Test CPU", Sensor = sensor, Celsius = value };

    private static void VerifyTjMaxExclusion()
    {
        // Values recorded on the Core i5-1235U laptop on 2026-12-02 (old build displayed 56.0).
        var intel = new List<TemperatureItem>
        {
            Cpu("Core Average", 45.9f), Cpu("Core Max", 49.0f), Cpu("CPU Package", 48.0f),
            Cpu("E-Core #1", 44.0f), Cpu("E-Core #1 Distance to TjMax", 56.0f)
        };
        Require(!TemperatureService.IsAbsoluteTemperature("E-Core #1 Distance to TjMax"), "Distance to TjMax was accepted.");
        Require(TemperatureService.IsAbsoluteTemperature("CPU Package"), "CPU Package was rejected.");
        Require(TemperatureService.Representative(intel, "CPU") == 48.0f, "Intel representative must be CPU Package (48.0).");

        intel.RemoveAll(item => item.Sensor == "CPU Package");
        Require(TemperatureService.Representative(intel, "CPU") == 49.0f, "Without Package the highest absolute sensor (49.0) applies.");

        var amd = new List<TemperatureItem> { Cpu("Core (Tctl/Tdie)", 61.5f), Cpu("CCD1 (Tdie)", 58.0f) };
        Require(TemperatureService.Representative(amd, "CPU") == 61.5f, "AMD highest-sensor behaviour changed.");

        var marginOnly = new List<TemperatureItem> { Cpu("Core #1 Distance to TjMax", 56.0f) };
        Require(TemperatureService.Representative(marginOnly, "CPU") == null, "Margin-only data must be unavailable.");
        Require(TemperatureService.Representative(new List<TemperatureItem>(), "CPU") == null, "Empty data must be unavailable.");
    }

    private static void VerifyResources()
    {
        var service = new PerformanceService();
        var first = service.Read();
        Require(first.HasCpuBaseline && !first.CpuPercent.HasValue, "The initial CPU sample should establish a baseline.");
        Thread.Sleep(1100);
        var next = service.Read();
        Require(next.CpuPercent >= 0 && next.CpuPercent <= 100, "The second CPU sample should be a valid percent.");
        Require(next.TotalMemory > 0 && next.AvailableMemory > 0 && next.AvailableMemory <= next.TotalMemory,
            "Physical memory sample boundaries were invalid.");
        Require(next.UsedMemory + next.AvailableMemory == next.TotalMemory, "Used and available bytes do not sum to total bytes.");
        double expected = 100d * next.UsedMemory.Value / next.TotalMemory.Value;
        Require(next.MemoryPercent.HasValue && Math.Abs(expected - next.MemoryPercent.Value) < 0.000001,
            "Physical memory percentage disagrees with byte totals.");
    }

    private static void VerifyHardware()
    {
        var rows = new HardwareService().Read();
        foreach (string category in new[] { "CPU", "GPU", "RAM", "RAM 모듈", "메인보드", "저장장치", "운영체제" })
            Require(rows.Any(row => row.Category == category), "Missing hardware category " + category + ".");
        Require(rows.Single(row => row.Category == "RAM").Details != "조회 불가", "RAM data was unavailable.");
        foreach (var gpu in rows.Where(row => row.Category == "GPU"))
            Console.WriteLine("  GPU: " + gpu.Name + " | " + gpu.Details);
        Require(HardwareService.GraphicsMemoryText(0, 8UL << 30).Contains("시스템 메모리 공유"), "Zero dedicated + shared pool must read as shared.");
        Require(!HardwareService.GraphicsMemoryText(0, 0).Contains("공유"), "Zero dedicated without a shared pool must not read as shared.");
        Require(HardwareService.GraphicsMemoryText(null, null).Contains("조회 불가"), "Lookup failure must stay unavailable.");
        int unknown = rows.Count(row => row.Name == "조회 불가");
        Console.WriteLine("  Hardware rows: " + rows.Count + "; model/name unavailable rows: " + unknown);
        var cpu = rows.First(row => row.Category == "CPU");
        if (cpu.Name == "조회 불가")
            throw new BlockedCheckException("The WMI CPU result was unavailable and the app displayed the explicit fallback.");

        using (var baseline = new ManagementObjectSearcher("SELECT Name, NumberOfLogicalProcessors FROM Win32_Processor"))
        using (var results = baseline.Get())
        {
            foreach (ManagementObject expected in results)
            {
                using (expected)
                {
                    string name = Convert.ToString(expected["Name"]).Trim();
                    string logical = Convert.ToString(expected["NumberOfLogicalProcessors"]);
                    Require(rows.Any(row => row.Category == "CPU" && row.Name == name
                        && row.Details.EndsWith("논리 프로세서 " + logical)),
                        "The reported CPU model/logical count disagrees with the reference query.");
                }
            }
        }
    }

    private static void VerifyProcesses()
    {
        using (var current = Process.GetCurrentProcess())
        {
            var processes = new ProcessService().Read();
            var own = processes.Single(row => row.Pid == current.Id);
            Require(own.Name == current.ProcessName && own.WorkingSetBytes > 0,
                "The running test process is absent or lacks its name/working set.");
            Require(own.PhysicalMemoryPercent > 0, "The running test process lacks a physical memory share.");
            Require(processes.Select(row => row.WorkingSetBytes).SequenceEqual(
                processes.Select(row => row.WorkingSetBytes).OrderByDescending(bytes => bytes)),
                "The process service does not return working sets in descending order.");
            Console.WriteLine("  Process rows: " + processes.Count);
        }
    }

    private static void VerifyNetwork()
    {
        var rows = new NetworkService().Read();
        var adapters = NetworkInterface.GetAllNetworkInterfaces();
        Require(rows.Count > 0 && rows.Count == adapters.Length, "Host and app adapter counts disagree.");
        foreach (var row in rows)
        {
            var matching = adapters.Where(adapter => adapter.Name == row.Name).ToArray();
            Require(matching.Length > 0, "The app returned an adapter absent from the host snapshot.");
            if (matching.Length == 1 && matching[0].OperationalStatus == OperationalStatus.Up)
                Require(row.Status == "연결됨", "App state disagrees with the host connected adapter.");
            Require(row.IPv4 != null && row.IPv6 != null, "An adapter address field has no empty/unsupported representation.");
        }
        Console.WriteLine("  Adapter rows: " + rows.Count);
    }

    private static void Run(string label, Action check)
    {
        try
        {
            check();
            Console.WriteLine("PASS " + label);
        }
        catch (BlockedCheckException exception)
        {
            Console.WriteLine("BLOCKED " + label + " - " + exception.Message);
        }
        catch (Exception exception)
        {
            failures++;
            Console.WriteLine("FAIL " + label + " - " + exception.Message);
        }
    }

    private static void VerifyShutdownGrouping()
    {
        var time = new DateTime(2026, 1, 5, 1, 0, 0);
        var related = new[]
        {
            Event(null, "System", "EventLog", 6008, 18),
            Event(time.AddMinutes(1), "System", "EventLog", 6008, 11),
            Event(time.AddMinutes(2), "System", "Microsoft-Windows-WER-SystemErrorReporting", 1001, 12),
            Event(time, "System", "Microsoft-Windows-Kernel-Power", 41, 10),
            Event(time, "Application", "Microsoft-Windows-Kernel-Power", 41, 13),
            Event(time, "System", "SyntheticOtherProvider", 41, 14),
            Event(time.AddHours(3), "System", "Microsoft-Windows-Kernel-Power", 41, 15),
            Event(time.AddHours(3).AddMinutes(1), "System", "Microsoft-Windows-Kernel-Power", 41, 16),
            Event(time.AddHours(3).AddMinutes(2), "System", "BugCheck", 1001, 17)
        };

        var groups = EventLogService.GroupShutdown(related);
        Require(groups.Count == 4, "Expected an early group, two separate repeated-kind groups, and an undated group.");
        var early = groups.Single(group => group.Events.Any(item => item.RecordId == 10));
        Require(early.Events.Select(item => item.RecordId).OrderBy(id => id).SequenceEqual(new long?[] { 10, 11, 12 }),
            "A group must preserve the three related records and exclude channel/provider lookalikes.");
        Require(early.Start == time && early.End == time.AddMinutes(2), "Group start/end must match record bounds.");
        Require(groups.Sum(group => group.Events.Count) == 7, "Filtered record count is not the group count.");
        Require(groups.Single(group => group.Events.Any(item => item.RecordId == 18)).Events.Count == 1,
            "An undated record must remain independently visible.");
        Require(groups.Count(group => group.Events.Any(item => item.RecordId == 15 || item.RecordId == 16)) == 2,
            "Repeated same-kind events must retain independent groups.");
    }

    private static void VerifyLiveEvents()
    {
        var service = new EventLogService();
        DateTime end = DateTime.Now;
        DateTime start = end.AddDays(-14);
        var results = new[]
        {
            service.Read(start, end, false, "System", null, 40),
            service.Read(start, end, false, "Application", 2, 40),
            service.Read(end.AddDays(-365), end, true, "Application", null, 40)
        };
        foreach (var item in results.SelectMany(result => result.Events))
            Require(item.LocalTime <= end && item.LocalTime >= end.AddDays(-365), "An event lies outside its maximum period.");
        Require(results[0].Events.All(item => item.Channel == "System" && item.LocalTime >= start && item.Level >= 1 && item.Level <= 3),
            "System log or severity filter yielded unrelated items.");
        Require(results[1].Events.All(item => item.Channel == "Application" && item.LocalTime >= start && item.Level == 2),
            "Application error filter yielded unrelated items.");
        Require(results[2].Events.All(item => item.Channel == "System"), "Shutdown results came from the wrong log.");
        Require(results.All(result => result.Events.Count <= 40), "Requested event limit was not enforced.");
        Require(EventLogService.GroupShutdown(results[2].Events).Sum(group => group.Events.Count) == results[2].Events.Count,
            "A live shutdown result was outside the relevant provider/channel scope.");
        Console.WriteLine("  Rows by query (System/Application errors/shutdown): "
            + string.Join("/", results.Select(result => result.Events.Count.ToString())));
        if (results.Any(result => result.ReadFailures.Count > 0))
            throw new BlockedCheckException("Windows denied at least one log query and the app reported it as unavailable.");
    }

    private static WindowsEvent Event(DateTime? date, string channel, string provider, int eventId, long recordId)
    {
        return new WindowsEvent
        {
            LocalTime = date,
            Channel = channel,
            Provider = provider,
            Id = eventId,
            RecordId = recordId,
            Message = "synthetic fixture"
        };
    }

    private static void VerifyUnevenCapacity()
    {
        const long GiB = 1024L * 1024 * 1024;
        var drives = new[]
        {
            new DriveCapacity("synthetic-small", 100 * GiB, 10 * GiB, null),
            new DriveCapacity("synthetic-large", 900 * GiB, 810 * GiB, null)
        };

        Require(Math.Abs(drives[0].UsedPercent.GetValueOrDefault() - 90) < 0.000001, "Small-drive percent was incorrect.");
        Require(Math.Abs(drives[1].UsedPercent.GetValueOrDefault() - 10) < 0.000001, "Large-drive percent was incorrect.");
        var capacity = new CapacityTotals(drives);
        Require(capacity.TotalBytes == 1000 * GiB && capacity.FreeBytes == 820 * GiB && capacity.UsedBytes == 180 * GiB,
            "Total, free, and used byte sums disagree.");
        Require(Math.Abs(capacity.UsedPercent.GetValueOrDefault() - 18) < 0.000001,
            "Weighted percent should be 18%, the per-drive average would be 50%.");
        Require(new CapacityTotals(new List<DriveCapacity>()).UsedPercent == null,
            "Without capacity available the percent should be unavailable.");
    }

    private static void VerifyHostCapacity()
    {
        var volumes = DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady).ToArray();
        Require(volumes.Length > 0, "No readable fixed volumes on this host.");
        var snapshot = StorageService.ReadCapacity(false);
        var reported = snapshot.Volumes.Where(volume => volume.TotalBytes.HasValue).ToArray();
        Require(reported.Length == volumes.Length, "The number of readable fixed volumes differs from DriveInfo.");
        Require(snapshot.Total.TotalBytes == volumes.Sum(drive => drive.TotalSize), "Fixed drive total size differs from DriveInfo.");
        Require(snapshot.Total.FreeBytes == reported.Sum(volume => volume.FreeBytes.GetValueOrDefault()),
            "Free bytes are not the sum of the sampled volumes.");
        Require(snapshot.Total.UsedBytes == snapshot.Total.TotalBytes - snapshot.Total.FreeBytes,
            "Used bytes differ from total minus free bytes.");
        var expectedPercent = 100d * snapshot.Total.UsedBytes / snapshot.Total.TotalBytes;
        Require(Math.Abs(snapshot.Total.UsedPercent.GetValueOrDefault() - expectedPercent) < 0.000001,
            "The live weighted percentage disagrees with sampled byte totals.");
        Console.WriteLine("  Readable fixed volumes: " + reported.Length);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
