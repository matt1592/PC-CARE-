using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;

namespace PCCare
{
    public sealed class ProcessItem
    {
        public string Name { get; set; }
        public int Pid { get; set; }
        public string Path { get; set; }
        public long? WorkingSetBytes { get; set; }
        public double? PhysicalMemoryPercent { get; set; }
    }

    public sealed class ProcessService
    {
        public List<ProcessItem> Read()
        {
            var result = new List<ProcessItem>();
            ulong? totalMemory = new PerformanceService().Read().TotalMemory;
            foreach (Process process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        var row = new ProcessItem { Name = process.ProcessName, Pid = process.Id, Path = "조회 불가" };
                        try { row.WorkingSetBytes = process.WorkingSet64; }
                        catch (Exception ex) when (IsProcessFailure(ex)) { }
                        if (row.WorkingSetBytes >= 0 && totalMemory > 0)
                            row.PhysicalMemoryPercent = 100d * row.WorkingSetBytes / totalMemory;
                        try { row.Path = process.MainModule?.FileName ?? row.Path; }
                        catch (Exception ex) when (IsProcessFailure(ex)) { }
                        result.Add(row);
                    }
                    catch (Exception ex) when (IsProcessFailure(ex)) { }
                }
            }

            return result.OrderByDescending(p => p.WorkingSetBytes).ToList();
        }

        private static bool IsProcessFailure(Exception ex) =>
            ex is Win32Exception || ex is InvalidOperationException || ex is NotSupportedException ||
            ex is UnauthorizedAccessException;
    }
}
