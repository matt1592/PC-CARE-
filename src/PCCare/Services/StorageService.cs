using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;

namespace PCCare
{
    public sealed class DriveCapacity
    {
        public string Name { get; }
        public long? TotalBytes { get; }
        public long? FreeBytes { get; }
        public long? UsedBytes => TotalBytes - FreeBytes;
        public double? UsedPercent => TotalBytes.HasValue && TotalBytes.Value > 0
            ? UsedBytes.Value * 100.0 / TotalBytes.Value
            : (double?)null;
        public string PhysicalDisk { get; }

        public DriveCapacity(string name, long? totalBytes, long? freeBytes, string physicalDisk)
        {
            Name = name;
            if (totalBytes > 0 && freeBytes >= 0 && freeBytes <= totalBytes)
            {
                TotalBytes = totalBytes;
                FreeBytes = freeBytes;
            }
            PhysicalDisk = physicalDisk;
        }
    }

    public sealed class CapacityTotals
    {
        public long TotalBytes { get; }
        public long FreeBytes { get; }
        public long UsedBytes => TotalBytes - FreeBytes;
        public double? UsedPercent => TotalBytes > 0 ? UsedBytes * 100.0 / TotalBytes : (double?)null;

        public CapacityTotals(IEnumerable<DriveCapacity> volumes)
        {
            foreach (DriveCapacity volume in volumes)
            {
                TotalBytes += volume.TotalBytes.GetValueOrDefault();
                FreeBytes += volume.FreeBytes.GetValueOrDefault();
            }
        }
    }

    public sealed class CapacitySnapshot
    {
        public IReadOnlyList<DriveCapacity> Volumes { get; }
        public CapacityTotals Total { get; }
        public int UnavailableCount { get; }
        public bool MappingAvailable { get; }

        internal CapacitySnapshot(List<DriveCapacity> volumes, bool mappingAvailable)
        {
            Volumes = volumes.AsReadOnly();
            Total = new CapacityTotals(volumes);
            UnavailableCount = volumes.Count(volume => !volume.TotalBytes.HasValue);
            MappingAvailable = mappingAvailable;
        }
    }

    public static class StorageService
    {
        private const string CimScope = @"root\cimv2";
        private const long KiB = 1024L;
        private const long MiB = KiB * 1024L;
        private const long GiB = MiB * 1024L;
        private const long TiB = GiB * 1024L;

        public static CapacitySnapshot ReadCapacity(bool includeMappings = true)
        {
            Dictionary<string, string> mappings = includeMappings ? ReadMappings() : null;
            var volumes = new List<DriveCapacity>();
            foreach (DriveInfo drive in DriveInfo.GetDrives().OrderBy(item => item.Name))
            {
                if (drive.DriveType != DriveType.Fixed)
                    continue;

                string name = drive.Name.TrimEnd('\\');
                string disk = null;
                mappings?.TryGetValue(name, out disk);
                try
                {
                    volumes.Add(drive.IsReady
                        ? new DriveCapacity(name, drive.TotalSize, drive.TotalFreeSpace, disk)
                        : new DriveCapacity(name, null, null, disk));
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                                   exception is SecurityException)
                {
                    volumes.Add(new DriveCapacity(name, null, null, disk));
                }
            }
            return new CapacitySnapshot(volumes, mappings != null);
        }

        public static string FormatBytes(long? bytes)
        {
            if (!bytes.HasValue) return "조회 불가";
            if (bytes.Value >= TiB) return FormatUnit(bytes.Value, TiB, "TiB");
            if (bytes.Value >= GiB) return FormatUnit(bytes.Value, GiB, "GiB");
            if (bytes.Value >= MiB) return FormatUnit(bytes.Value, MiB, "MiB");
            if (bytes.Value >= KiB) return FormatUnit(bytes.Value, KiB, "KiB");
            return bytes.Value.ToString("N0", CultureInfo.CurrentCulture) + " B";
        }

        private static string FormatUnit(long bytes, long unit, string label)
        {
            return ((double)bytes / unit).ToString("N1", CultureInfo.CurrentCulture) + " " + label;
        }

        private static Dictionary<string, string> ReadMappings()
        {
            try
            {
                var diskNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var partitionNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var logicalNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var volumeDisks = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                ReadWmi(CimScope, "SELECT DeviceID, Index, Model FROM Win32_DiskDrive", disk =>
                {
                    string number = Convert.ToString(disk["Index"], CultureInfo.InvariantCulture);
                    string model = Convert.ToString(disk["Model"], CultureInfo.CurrentCulture);
                    diskNames[disk.Path.RelativePath] = string.IsNullOrWhiteSpace(model)
                        ? "디스크 " + number
                        : "디스크 " + number + " · " + model.Trim();
                });
                ReadWmi(CimScope, "SELECT Antecedent, Dependent FROM Win32_DiskDriveToDiskPartition", relation =>
                {
                    if (diskNames.TryGetValue(RelativePath(relation["Antecedent"]), out string diskName))
                        partitionNames[RelativePath(relation["Dependent"])] = diskName;
                });
                ReadWmi(CimScope, "SELECT DeviceID FROM Win32_LogicalDisk WHERE DriveType = 3", logical =>
                {
                    logicalNames[logical.Path.RelativePath] = Convert.ToString(logical["DeviceID"],
                        CultureInfo.InvariantCulture);
                });
                ReadWmi(CimScope, "SELECT Antecedent, Dependent FROM Win32_LogicalDiskToPartition", relation =>
                {
                    if (!partitionNames.TryGetValue(RelativePath(relation["Antecedent"]), out string diskName) ||
                        !logicalNames.TryGetValue(RelativePath(relation["Dependent"]), out string drive))
                        return;

                    if (!volumeDisks.TryGetValue(drive, out List<string> models))
                    {
                        models = new List<string>();
                        volumeDisks.Add(drive, models);
                    }
                    if (!models.Contains(diskName))
                        models.Add(diskName);
                });
                return volumeDisks.ToDictionary(pair => pair.Key, pair => string.Join(", ", pair.Value),
                    StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception exception) when (IsWmiFailure(exception))
            {
                return null;
            }
        }

        private static string RelativePath(object path)
        {
            string text = Convert.ToString(path, CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(text) ? string.Empty : new ManagementPath(text).RelativePath;
        }

        internal static void ReadWmi(string scope, string query, Action<ManagementObject> consume)
        {
            var options = new EnumerationOptions
            {
                ReturnImmediately = true,
                Rewindable = false,
                Timeout = TimeSpan.FromSeconds(5)
            };
            using (var search = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query), options))
            using (ManagementObjectCollection result = search.Get())
            {
                foreach (ManagementObject item in result)
                {
                    using (item)
                        consume(item);
                }
            }
        }

        internal static bool IsWmiFailure(Exception exception)
        {
            return exception is ManagementException || exception is UnauthorizedAccessException ||
                   exception is SecurityException || exception is COMException;
        }

        internal static bool IsWmiAccessDenied(Exception exception)
        {
            return exception is UnauthorizedAccessException || exception is SecurityException ||
                   exception.HResult == unchecked((int)0x80070005) ||
                   exception.HResult == unchecked((int)0x80041003) ||
                   exception is ManagementException management && management.ErrorCode == ManagementStatus.AccessDenied;
        }
    }
}
