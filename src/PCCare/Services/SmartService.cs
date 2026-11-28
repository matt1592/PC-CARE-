using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PCCare
{
    public sealed class SmartDisk
    {
        public string Model { get; internal set; }
        public string Media { get; internal set; }
        public string Bus { get; internal set; }
        public long? SizeBytes { get; internal set; }
        public ushort? HealthCode { get; internal set; }
        public string Operation { get; internal set; }
        public int? Temperature { get; internal set; }
        public ulong? PowerOnHours { get; internal set; }
        public byte? Wear { get; internal set; }
        public ulong? ReadErrors { get; internal set; }
        public ulong? WriteErrors { get; internal set; }
        public ulong? UncorrectedReadErrors { get; internal set; }
        public ulong? UncorrectedWriteErrors { get; internal set; }
        public ulong? NvmeMediaErrors { get; internal set; }
        public ulong? NvmeErrorLogEntries { get; internal set; }
        public byte? NvmeCriticalWarning { get; internal set; }
        public string CounterStatus { get; internal set; }

        public string Health
        {
            get
            {
                if (HealthCode == 2)
                    return "오류";
                if (HealthCode == 1 || NvmeCriticalWarning > 0)
                    return "주의";
                if (HealthCode == 0 || NvmeCriticalWarning == 0)
                    return "정상";
                return "조회 불가";
            }
        }

        public string NvmeWarning
        {
            get
            {
                if (!NvmeCriticalWarning.HasValue)
                    return "조회 불가";
                byte code = NvmeCriticalWarning.Value;
                if (code == 0)
                    return "보고된 경고 없음";

                var warnings = new List<string>();
                if ((code & 0x01) != 0) warnings.Add("예비 공간 부족");
                if ((code & 0x02) != 0) warnings.Add("온도 임계값 벗어남");
                if ((code & 0x04) != 0) warnings.Add("신뢰성 저하");
                if ((code & 0x08) != 0) warnings.Add("읽기 전용 상태");
                if ((code & 0x10) != 0) warnings.Add("휘발성 메모리 백업 오류");
                if ((code & 0xE0) != 0)
                {
                    warnings.Add("추가 경고 코드 0x" + (code & 0xE0).ToString("X2", CultureInfo.InvariantCulture));
                }
                return string.Join(" · ", warnings);
            }
        }
    }

    public sealed class SmartSnapshot
    {
        public IReadOnlyList<SmartDisk> Disks { get; }
        public string Status { get; }

        internal SmartSnapshot(List<SmartDisk> disks, string status)
        {
            Disks = disks.AsReadOnly();
            Status = status;
        }
    }

    public static class SmartService
    {
        private const string Scope = @"root\Microsoft\Windows\Storage";
        private const string Unavailable = "조회 불가";

        public static SmartSnapshot Read()
        {
            var disks = new List<SmartDisk>();
            var identities = new List<Tuple<string, string>>();
            string status = null;
            try
            {
                StorageService.ReadWmi(Scope,
                    "SELECT ObjectId, UniqueId, Model, FriendlyName, MediaType, BusType, Size, HealthStatus, OperationalStatus, OperationalDetails FROM MSFT_PhysicalDisk",
                    disk =>
                    {
                        var identity = Tuple.Create(disk.Path.RelativePath, Text(disk["UniqueId"]));
                        disks.Add(new SmartDisk
                        {
                            Model = Text(disk["Model"]) ?? Text(disk["FriendlyName"]) ?? Unavailable,
                            Media = MediaName(disk["MediaType"] as ushort?),
                            Bus = BusName(disk["BusType"] as ushort?),
                            SizeBytes = Size(disk["Size"]),
                            HealthCode = disk["HealthStatus"] as ushort?,
                            Operation = DescribeOperation(disk["OperationalStatus"] as ushort[], disk["OperationalDetails"] as string[]),
                            CounterStatus = "장치에서 제공한 상세 계수 없음"
                        });
                        identities.Add(identity);
                    });
            }
            catch (Exception exception) when (StorageService.IsWmiFailure(exception))
            {
                status = StorageService.IsWmiAccessDenied(exception)
                    ? "Windows 저장장치 상태 조회 권한이 없습니다."
                    : "Windows 저장장치 공급자가 상태를 반환하지 않았습니다.";
            }

            if (disks.Count > 0)
            {
                ReadDeviceDetails(disks, identities);
                return new SmartSnapshot(disks, status ?? "Windows에서 물리 저장장치 목록을 읽었습니다.");
            }

            try
            {
                StorageService.ReadWmi(@"root\cimv2", "SELECT Model, Size FROM Win32_DiskDrive", disk =>
                    disks.Add(new SmartDisk
                    {
                        Model = Text(disk["Model"]) ?? Unavailable,
                        SizeBytes = Size(disk["Size"]),
                        Media = Unavailable,
                        Bus = Unavailable,
                        Operation = Unavailable,
                        CounterStatus = "Windows 저장장치 공급자 조회 불가"
                    }));
            }
            catch (Exception exception) when (StorageService.IsWmiFailure(exception))
            {
                return new SmartSnapshot(disks, status ?? "물리 저장장치 목록을 읽을 수 없습니다.");
            }
            return new SmartSnapshot(disks, status ?? "저장장치 상세 상태를 확인할 수 없습니다.");
        }

        private static void ReadDeviceDetails(List<SmartDisk> disks, List<Tuple<string, string>> identities)
        {
            var numbers = disks.Any(disk => disk.Bus == "NVMe") ? FindNvmeDiskNumbers() : null;
            var uniqueIds = identities.Where(identity => identity.Item2 != null)
                .GroupBy(identity => identity.Item2, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1)
                .Select(group => group.Key);
            var unambiguous = new HashSet<string>(uniqueIds, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < disks.Count; i++)
            {
                SmartDisk disk = disks[i];
                string uniqueId = identities[i].Item2;
                if (disk.Bus == "NVMe" && numbers != null && unambiguous.Contains(uniqueId) &&
                    numbers.TryGetValue(uniqueId, out uint number) && NvmeHealthReader.TryRead(number, disk))
                {
                    continue;
                }
                ReadCounters(disk, identities[i].Item1);
            }
        }

        private static Dictionary<string, uint> FindNvmeDiskNumbers()
        {
            try
            {
                var numbers = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
                var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                StorageService.ReadWmi(Scope, "SELECT Number, UniqueId FROM MSFT_Disk WHERE BusType = 17", disk =>
                {
                    string uniqueId = Text(disk["UniqueId"]);
                    if (uniqueId != null && disk["Number"] is uint number && number != uint.MaxValue)
                    {
                        if (numbers.ContainsKey(uniqueId))
                            duplicates.Add(uniqueId);
                        else
                            numbers.Add(uniqueId, number);
                    }
                });
                foreach (string duplicate in duplicates)
                    numbers.Remove(duplicate);
                return numbers;
            }
            catch (Exception exception) when (StorageService.IsWmiFailure(exception))
            {
                return null;
            }
        }

        private static void ReadCounters(SmartDisk disk, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                StorageService.ReadWmi(Scope,
                    "ASSOCIATORS OF {" + path + "} WHERE AssocClass = MSFT_PhysicalDiskToStorageReliabilityCounter ResultClass = MSFT_StorageReliabilityCounter",
                    counter =>
                    {
                        // A zero temperature can also be the provider's missing reading.
                        byte? temperature = counter["Temperature"] as byte?;
                        disk.Temperature = temperature > 0 ? temperature : null;
                        disk.PowerOnHours = Unsigned(counter["PowerOnHours"]);
                        disk.Wear = counter["Wear"] as byte?;
                        disk.ReadErrors = Unsigned(counter["ReadErrorsTotal"]);
                        disk.WriteErrors = Unsigned(counter["WriteErrorsTotal"]);
                        disk.UncorrectedReadErrors = Unsigned(counter["ReadErrorsUncorrected"]);
                        disk.UncorrectedWriteErrors = Unsigned(counter["WriteErrorsUncorrected"]);

                        if (disk.Temperature.HasValue || disk.PowerOnHours.HasValue || disk.Wear.HasValue ||
                            disk.ReadErrors.HasValue || disk.WriteErrors.HasValue || disk.UncorrectedReadErrors.HasValue ||
                            disk.UncorrectedWriteErrors.HasValue)
                        {
                            disk.CounterStatus = "읽을 수 있는 항목 표시";
                        }
                    });
            }
            catch (Exception exception) when (StorageService.IsWmiFailure(exception))
            {
                disk.CounterStatus = StorageService.IsWmiAccessDenied(exception)
                    ? "상세 계수 조회 권한 없음"
                    : "장치 또는 Windows 공급자가 상세 계수를 제공하지 않음";
            }
        }

        private static string Text(object value)
        {
            string text = Convert.ToString(value, CultureInfo.CurrentCulture);
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static long? Size(object value)
        {
            ulong? bytes = Unsigned(value);
            return bytes.HasValue && bytes.Value > 0 && bytes.Value <= long.MaxValue ? (long?)bytes.Value : null;
        }

        private static ulong? Unsigned(object value)
        {
            if (value == null)
                return null;
            return Convert.ToUInt64(value, CultureInfo.InvariantCulture);
        }

        private static string BusName(ushort? type)
        {
            switch (type)
            {
                case 1: return "SCSI";
                case 2: return "ATAPI";
                case 3: return "ATA";
                case 4: return "IEEE 1394";
                case 5: return "SSA";
                case 6: return "Fibre Channel";
                case 7: return "USB";
                case 8: return "RAID";
                case 9: return "iSCSI";
                case 10: return "SAS";
                case 11: return "SATA";
                case 12: return "SD";
                case 13: return "MMC";
                case 15: return "가상 디스크";
                case 16: return "Storage Spaces";
                case 17: return "NVMe";
                default: return Unavailable;
            }
        }

        private static string MediaName(ushort? type)
        {
            switch (type)
            {
                case 3: return "HDD";
                case 4: return "SSD";
                case 5: return "SCM";
                default: return Unavailable;
            }
        }

        private static string DescribeOperation(ushort[] codes, string[] details)
        {
            var values = new List<string>();
            if (codes != null)
                values.AddRange(codes.Select(DescribeCode));
            if (details != null)
                values.AddRange(details.Where(info => !string.IsNullOrWhiteSpace(info)));
            return values.Count == 0 ? Unavailable : string.Join(" · ", values.Distinct());
        }

        private static string DescribeCode(ushort code)
        {
            switch (code)
            {
                case 0: return Unavailable;
                case 2: return "동작 정상";
                case 3: return "성능 저하";
                case 4: return "점검 필요";
                case 5: return "장애 예측";
                case 6: return "동작 오류";
                case 7: return "복구 불가 오류";
                case 12: return "장치 응답 없음";
                case 13: return "장치 연결 끊김";
                case 0xD004: return "미디어 오류";
                case 0xD007: return "입출력 오류";
                default: return "동작 코드 " + code.ToString(CultureInfo.InvariantCulture);
            }
        }
    }
}
