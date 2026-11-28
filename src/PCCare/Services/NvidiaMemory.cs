using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace PCCare
{
    internal static class NvidiaMemory
    {
        internal static Dictionary<string, ulong> Read()
        {
            var result = new Dictionary<string, ulong>(StringComparer.OrdinalIgnoreCase);
            var ambiguous = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (nvmlInit_v2() != 0)
                    return result;
                try
                {
                    if (nvmlDeviceGetCount_v2(out uint count) != 0)
                        return result;
                    for (uint i = 0; i < Math.Min(count, 64); i++)
                    {
                        var name = new StringBuilder(96);
                        if (nvmlDeviceGetHandleByIndex_v2(i, out IntPtr handle) != 0 ||
                            nvmlDeviceGetName(handle, name, (uint)name.Capacity) != 0 ||
                            nvmlDeviceGetMemoryInfo(handle, out Memory memory) != 0 || memory.Total == 0)
                            continue;
                        string model = name.ToString().Trim();
                        if (result.ContainsKey(model))
                            ambiguous.Add(model);
                        else
                            result.Add(model, memory.Total);
                    }
                }
                finally { nvmlShutdown(); }
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException) { }

            foreach (string model in ambiguous)
                result.Remove(model);
            return result;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Memory
        {
            public ulong Total, Free, Used;
        }

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlInit_v2();

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlShutdown();

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlDeviceGetCount_v2(out uint count);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlDeviceGetName(IntPtr device, StringBuilder name, uint length);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out Memory memory);
    }
}
