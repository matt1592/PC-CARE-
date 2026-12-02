using System;
using System.Collections.Generic;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace PCCare
{
    public sealed class TemperatureItem
    {
        public string Kind { get; set; }
        public string Device { get; set; }
        public string Sensor { get; set; }
        public float Celsius { get; set; }
    }

    public sealed class TemperatureService : IDisposable
    {
        private readonly Computer computer;
        private bool open;

        public TemperatureService() : this(includeCpu: true, includeGpu: true) { }

        internal TemperatureService(bool includeCpu, bool includeGpu)
        {
            computer = new Computer { IsCpuEnabled = includeCpu, IsGpuEnabled = includeGpu };
        }

        public List<TemperatureItem> Read()
        {
            if (!open)
            {
                computer.Open();
                open = true;
            }

            var items = new List<TemperatureItem>();
            foreach (IHardware hardware in computer.Hardware)
            {
                string kind;
                switch (hardware.HardwareType)
                {
                    case HardwareType.Cpu: kind = "CPU"; break;
                    case HardwareType.GpuAmd:
                    case HardwareType.GpuNvidia:
                    case HardwareType.GpuIntel: kind = "GPU"; break;
                    default: continue;
                }
                try { ReadHardware(hardware, kind, items); }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is InvalidOperationException ||
                    ex is System.ComponentModel.Win32Exception || ex is System.IO.IOException) { }
            }
            return items.OrderBy(item => item.Kind).ThenBy(item => item.Device).ThenBy(item => item.Sensor).ToList();
        }

        private static void ReadHardware(IHardware hardware, string kind, List<TemperatureItem> items)
        {
            hardware.Update();
            foreach (ISensor sensor in hardware.Sensors)
            {
                float? value = sensor.Value;
                if (sensor.SensorType != SensorType.Temperature || !value.HasValue || !IsValid(value.Value) ||
                    !IsAbsoluteTemperature(sensor.Name))
                    continue;
                items.Add(new TemperatureItem { Kind = kind, Device = hardware.Name, Sensor = sensor.Name, Celsius = value.Value });
            }
            foreach (IHardware child in hardware.SubHardware)
                ReadHardware(child, kind, items);
        }

        internal static bool IsValid(float value) =>
            value != 0f && !float.IsInfinity(value) && !float.IsNaN(value);

        // LibreHardwareMonitor reports "Distance to TjMax" with the Temperature sensor type, but it is
        // the remaining margin to the junction limit, not a measured temperature.
        public static bool IsAbsoluteTemperature(string sensorName) =>
            sensorName == null || sensorName.IndexOf("TjMax", StringComparison.OrdinalIgnoreCase) < 0;

        // Representative value: CPU Package when the CPU reports one (Intel); otherwise the highest
        // absolute sensor (AMD Tctl/Tdie, CCD). Returns null when no absolute sensor exists.
        public static float? Representative(IEnumerable<TemperatureItem> readings, string kind)
        {
            var absolute = readings.Where(item => item.Kind == kind && IsValid(item.Celsius) &&
                IsAbsoluteTemperature(item.Sensor)).ToList();
            if (kind == "CPU")
            {
                TemperatureItem package = absolute.FirstOrDefault(item =>
                    string.Equals(item.Sensor, "CPU Package", StringComparison.OrdinalIgnoreCase));
                if (package != null)
                    return package.Celsius;
            }
            return absolute.Count == 0 ? (float?)null : absolute.Max(item => item.Celsius);
        }

        public void Dispose()
        {
            if (!open)
                return;
            computer.Close();
            open = false;
        }
    }
}
