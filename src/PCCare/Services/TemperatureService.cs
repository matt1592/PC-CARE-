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
                if (sensor.SensorType != SensorType.Temperature || !value.HasValue || !IsValid(value.Value))
                    continue;
                items.Add(new TemperatureItem { Kind = kind, Device = hardware.Name, Sensor = sensor.Name, Celsius = value.Value });
            }
            foreach (IHardware child in hardware.SubHardware)
                ReadHardware(child, kind, items);
        }

        internal static bool IsValid(float value) =>
            value != 0f && !float.IsInfinity(value) && !float.IsNaN(value);

        public void Dispose()
        {
            if (!open)
                return;
            computer.Close();
            open = false;
        }
    }
}
