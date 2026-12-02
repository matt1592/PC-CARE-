using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace PCCare
{
    public sealed class DashboardPage : UserControl
    {
        private readonly PerformanceService performance = new PerformanceService();
        private readonly TemperatureService temperature = new TemperatureService();
        private readonly Timer timer = new Timer { Interval = 1000 };
        private readonly Queue<SamplePoint> history = new Queue<SamplePoint>();
        private readonly Chart cpuChart;
        private readonly Chart memoryChart;
        private readonly Label cpuValue;
        private readonly Label memoryValue;
        private readonly Label storageValue = View.Note("전체 저장 공간 조회 중");
        private readonly ProgressBar storageBar = new ProgressBar { Dock = DockStyle.Fill, Height = 13 };
        private readonly Label diagnostics = View.Note("최근 24시간 시스템 진단 조회 중");
        private readonly Label temperatures = View.Note("CPU·GPU 센서 조회 중");
        private readonly DataGridView sensors = View.Grid();
        private readonly FlowLayoutPanel cpuAccess = View.Bar();
        private readonly Label cpuAccessMessage = View.Note("CPU 온도를 보려면 일시적 권한이 필요합니다.");
        private readonly Button enableCpuTemperature;
        private readonly bool alreadyElevated = CpuTemperatureSession.IsAdministrator();
        private List<TemperatureItem> regularReadings = new List<TemperatureItem>();
        private List<TemperatureItem> elevatedReadings = new List<TemperatureItem>();
        private CpuTemperatureSession cpuTemperatureSession;
        private DateTime lastElevatedReading;
        private DateTime nextSlowRead;
        private DateTime nextEventRead;
        private bool slowReadRunning;
        private bool closed;

        public DashboardPage()
        {
            var page = View.Page(this, "대시보드");
            View.AddRow(page, View.Note("CPU와 메모리를 1초 간격으로 측정합니다. 그래프에는 최근 60초가 표시됩니다."));
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.Controls.Add(CreateChart("전체 CPU", View.Blue, out cpuChart, out cpuValue), 0, 0);
            charts.Controls.Add(CreateChart("물리 메모리", View.Green, out memoryChart, out memoryValue), 1, 0);
            View.AddRow(page, charts, SizeType.Percent, 56);

            var health = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Margin = new Padding(0), BackColor = Color.White, Padding = new Padding(12, 7, 12, 8) };
            health.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            View.AddRow(health, storageValue);
            View.AddRow(health, storageBar, SizeType.Absolute, 19);
            View.AddRow(health, diagnostics);
            View.AddRow(health, temperatures);
            enableCpuTemperature = View.Button("CPU 온도 켜기", EnableCpuTemperature);
            cpuAccess.Margin = new Padding(0);
            cpuAccessMessage.Margin = new Padding(0, 9, 8, 0);
            cpuAccess.Controls.Add(cpuAccessMessage);
            cpuAccess.Controls.Add(enableCpuTemperature);
            cpuAccess.Visible = !alreadyElevated;
            View.AddRow(health, cpuAccess);

            View.Column(sensors, "구분", 70);
            View.Column(sensors, "장치", 275);
            View.Column(sensors, "센서", 124, fill: true);
            View.Column(sensors, "온도 °C", 95, typeof(float), "N1");
            View.AddRow(health, sensors, SizeType.Percent, 100);
            View.AddRow(page, health, SizeType.Percent, 44);

            timer.Tick += Tick;
            Load += (sender, e) =>
            {
                if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                    return;
                timer.Start();
                Tick(this, EventArgs.Empty);
            };
            VisibleChanged += (sender, e) =>
            {
                if (Visible && timer.Enabled)
                    DrawHistory(DateTime.Now);
            };
        }

        private static Control CreateChart(string title, Color color, out Chart chart, out Label value)
        {
            var card = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, BackColor = Color.White, Padding = new Padding(12, 8, 12, 6) };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var label = View.Note(title);
            label.ForeColor = View.Ink;
            label.Font = new Font("맑은 고딕", 11F, FontStyle.Bold);
            View.AddRow(card, label);
            value = View.Note("측정 중");
            value.ForeColor = color;
            View.AddRow(card, value);
            chart = new Chart { Dock = DockStyle.Fill, BackColor = Color.White, AccessibleName = title + " 최근 60초 그래프", Margin = new Padding(0) };
            var area = new ChartArea();
            area.BackColor = Color.White;
            area.AxisX.LabelStyle.Format = "mm:ss";
            area.AxisX.Interval = 15;
            area.AxisX.IntervalType = DateTimeIntervalType.Seconds;
            area.AxisX.MajorGrid.LineColor = Color.FromArgb(220, 232, 241);
            area.AxisY.MajorGrid.LineColor = area.AxisX.MajorGrid.LineColor;
            area.AxisY.Minimum = 0;
            area.AxisY.Maximum = 100;
            area.AxisY.Interval = 25;
            area.AxisY.LabelStyle.Format = "0'%'";
            chart.ChartAreas.Add(area);
            chart.Series.Add(new Series
            {
                Name = title, ChartType = SeriesChartType.Line, Color = color, BorderWidth = 3,
                XValueType = ChartValueType.DateTime, YValueType = ChartValueType.Double,
                EmptyPointStyle = { Color = Color.Transparent, BorderColor = Color.Transparent }
            });
            View.AddRow(card, chart, SizeType.Percent, 100);
            return card;
        }

        private async void Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            if (elevatedReadings.Count > 0 && DateTime.UtcNow - lastElevatedReading > TimeSpan.FromSeconds(10))
            {
                elevatedReadings.Clear();
                cpuAccessMessage.Text = "CPU 센서 값 갱신을 기다리고 있습니다.";
                RenderTemperatures();
            }

            ResourceSample sample = performance.Read();
            history.Enqueue(new SamplePoint { At = now, Sample = sample });
            while (history.Count > 0 && history.Peek().At < now.AddSeconds(-60))
                history.Dequeue();

            if (!Visible)
                return;

            cpuValue.Text = sample.CpuPercent.HasValue ? $"{sample.CpuPercent:N1}%" :
                sample.HasCpuBaseline ? "첫 측정값 대기 중" : "조회 불가";
            memoryValue.Text = sample.MemoryPercent.HasValue
                ? $"{sample.MemoryPercent:N1}%  ·  사용 {HardwareService.Bytes(sample.UsedMemory)}  /  전체 {HardwareService.Bytes(sample.TotalMemory)}  ·  가용 {HardwareService.Bytes(sample.AvailableMemory)}"
                : "조회 불가";
            memoryValue.MaximumSize = new Size(Math.Max(180, memoryChart.Width), 0);
            DrawHistory(now);
            if (slowReadRunning || now < nextSlowRead)
                return;

            slowReadRunning = true;
            nextSlowRead = now.AddSeconds(10);
            bool readEvents = now >= nextEventRead;
            if (readEvents)
                nextEventRead = now.AddMinutes(1);
            try
            {
                DashboardDetails details = await Task.Run(() => ReadDetails(now, readEvents));
                if (closed)
                    return;

                var total = details.Capacity;
                storageValue.Text = total?.UsedPercent != null
                    ? $"전체 저장 공간  {total.UsedPercent:N1}%  ·  사용 {StorageService.FormatBytes(total.UsedBytes)}  /  전체 {StorageService.FormatBytes(total.TotalBytes)}  ·  여유 {StorageService.FormatBytes(total.FreeBytes)}"
                    : "전체 저장 공간 · 조회 불가";
                storageBar.Value = (int)Math.Round(total?.UsedPercent ?? 0);
                regularReadings = details.Sensors;
                RenderTemperatures();

                if (readEvents)
                {
                    if (details.Events == null || details.Events.ReadFailures.Count == 2)
                    {
                        diagnostics.Text = "최근 24시간 시스템 진단 · 로그 조회 불가";
                        diagnostics.ForeColor = View.Warning;
                    }
                    else
                    {
                        int errors = details.Events.Events.Count(item => item.Level == 1 || item.Level == 2);
                        int warnings = details.Events.Events.Count(item => item.Level == 3);
                        diagnostics.Text = $"최근 24시간 진단  ·  오류/치명적 {errors}건  ·  경고 {warnings}건" +
                            (details.Events.Limited ? "  ·  최신 300건 기준" : "") +
                            (details.Events.ReadFailures.Count == 0 ? "" : "  ·  일부 로그 조회 불가");
                        diagnostics.ForeColor = errors > 0 ? View.Error : warnings > 0 || details.Events.ReadFailures.Count > 0 ? View.Warning : View.Green;
                    }
                }
            }
            finally
            {
                slowReadRunning = false;
                if (closed)
                    temperature.Dispose();
            }
        }

        private DashboardDetails ReadDetails(DateTime now, bool readEvents)
        {
            var details = new DashboardDetails();
            try { details.Capacity = StorageService.ReadCapacity(false).Total; }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { }

            try { details.Sensors = temperature.Read(); }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is InvalidOperationException ||
                ex is System.ComponentModel.Win32Exception || ex is System.IO.IOException ||
                ex is System.Security.SecurityException || ex is TypeInitializationException ||
                ex is DllNotFoundException || ex is EntryPointNotFoundException) { }

            if (readEvents)
                details.Events = new EventLogService().Read(now.AddDays(-1), now, false, null, null);
            return details;
        }

        private async void EnableCpuTemperature(object sender, EventArgs e)
        {
            if (closed || cpuTemperatureSession != null)
                return;

            enableCpuTemperature.Enabled = false;
            cpuAccessMessage.Text = "Windows 관리자 승인 대기 중입니다.";
            CpuTemperatureSession session = null;
            try
            {
                session = new CpuTemperatureSession();
                cpuTemperatureSession = session;
                var updates = new Progress<List<TemperatureItem>>(readings =>
                {
                    if (closed || cpuTemperatureSession != session)
                        return;

                    lastElevatedReading = DateTime.UtcNow;
                    elevatedReadings = readings;
                    cpuAccessMessage.Text = readings.Count > 0
                        ? "CPU 온도 측정 중 · PC CARE를 닫을 때까지 유지됩니다."
                        : "승인됨 · CPU 센서 값을 기다리고 있습니다.";
                    enableCpuTemperature.Text = "승인됨";
                    RenderTemperatures();
                });
                await session.RunAsync(updates);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                if (!closed)
                    cpuAccessMessage.Text = "승인이 취소되었습니다. CPU 온도를 보려면 일시적 권한이 필요합니다.";
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is System.IO.InvalidDataException ||
                ex is UnauthorizedAccessException ||
                ex is InvalidOperationException || ex is Win32Exception || ex is System.Security.SecurityException)
            {
                if (!closed)
                    cpuAccessMessage.Text = "CPU 온도 측정을 시작하거나 유지할 수 없습니다. 다시 시도할 수 있습니다.";
            }
            finally
            {
                session?.Dispose();
                cpuTemperatureSession = null;
                if (!closed)
                {
                    elevatedReadings.Clear();
                    enableCpuTemperature.Text = "CPU 온도 켜기";
                    enableCpuTemperature.Enabled = true;
                    RenderTemperatures();
                }
            }
        }

        private void RenderTemperatures()
        {
            bool regularCpu = regularReadings.Any(t => t.Kind == "CPU");
            cpuAccess.Visible = !alreadyElevated && (!regularCpu || cpuTemperatureSession != null);
            var displayed = elevatedReadings.Count == 0 ? regularReadings :
                elevatedReadings.Concat(regularReadings.Where(t => t.Kind != "CPU")).ToList();

            temperatures.Text = "온도  CPU " + Highest(displayed, "CPU") + "  ·  GPU " + Highest(displayed, "GPU") +
                "  |  장치·드라이버·권한에 따라 센서 값이 제공됩니다.";
            temperatures.ForeColor = displayed.Any(t => t.Kind == "CPU") && displayed.Any(t => t.Kind == "GPU")
                ? View.Green : View.Warning;
            sensors.Rows.Clear();
            foreach (TemperatureItem row in displayed)
                sensors.Rows.Add(row.Kind, row.Device, row.Sensor, row.Celsius);
        }

        private static string Highest(List<TemperatureItem> readings, string kind)
        {
            float? value = TemperatureService.Representative(readings, kind);
            bool package = kind == "CPU" && readings.Any(item => item.Kind == kind &&
                string.Equals(item.Sensor, "CPU Package", StringComparison.OrdinalIgnoreCase));
            return value.HasValue ? $"{value:N1} °C ({(package ? "CPU Package" : "최고 센서")})" : "조회 불가";
        }

        private void DrawHistory(DateTime now)
        {
            Redraw(cpuChart, now, s => s.CpuPercent);
            Redraw(memoryChart, now, s => s.MemoryPercent);
        }

        private void Redraw(Chart chart, DateTime now, Func<ResourceSample, double?> read)
        {
            var axis = chart.ChartAreas[0].AxisX;
            axis.Minimum = now.AddSeconds(-60).ToOADate();
            axis.Maximum = now.ToOADate();
            DataPointCollection points = chart.Series[0].Points;
            points.Clear();
            foreach (SamplePoint item in history)
            {
                double? value = read(item.Sample);
                if (item.At >= now.AddSeconds(-60))
                    points.Add(new DataPoint(item.At.ToOADate(), value ?? 0) { IsEmpty = !value.HasValue });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !closed)
            {
                closed = true;
                timer.Dispose();
                cpuTemperatureSession?.Dispose();
                if (!slowReadRunning)
                    temperature.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class SamplePoint
        {
            public DateTime At;
            public ResourceSample Sample;
        }

        private sealed class DashboardDetails
        {
            public CapacityTotals Capacity;
            public List<TemperatureItem> Sensors = new List<TemperatureItem>();
            public EventResults Events;
        }
    }
}
