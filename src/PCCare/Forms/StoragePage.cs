using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCCare
{
    public sealed partial class StoragePage : UserControl
    {
        private const string Unavailable = "조회 불가";
        private CancellationTokenSource scanCancellation;
        private bool smartRequested;

        public StoragePage()
        {
            InitializeComponent();
            View.StyleButton(capacityRefresh);
            View.StyleButton(smartRefresh);
            View.StyleButton(pickFolder);
            View.StyleButton(startScan);
            View.StyleButton(cancelScan);
            ConfigureGrid(capacityGrid);
            ConfigureGrid(smartGrid);
            ConfigureGrid(scanGrid);

            capacityGrid.Columns.AddRange(
                Column("Drive", "드라이브", 60),
                Column("Disk", "연결 디스크", 210),
                Column("Total", "전체", 78, typeof(long)),
                Column("Used", "사용", 78, typeof(long)),
                Column("Free", "여유", 78, typeof(long)),
                Column("Usage", "사용률", 92, typeof(double)));
            capacityGrid.CellFormatting += FormatCapacityCell;

            smartGrid.Columns.AddRange(
                Column("Disk", "물리 저장장치 모델", 220),
                Column("Media", "매체", 63),
                Column("Bus", "연결 방식", 70),
                Column("Size", "용량", 74, typeof(long)),
                Column("Health", "건강 상태", 75),
                Column("Operation", "동작 상태", 150));
            smartGrid.CellFormatting += FormatSmartCell;

            scanGrid.AutoGenerateColumns = false;
            scanGrid.Columns.AddRange(
                Column("Name", "파일명", 170),
                Column("FullPath", "전체 경로", 324),
                Column("Bytes", "크기", 82, typeof(long)));
            scanGrid.CellFormatting += FormatScanCell;
        }

        private async void StoragePage_Load(object sender, EventArgs e)
        {
            if (!DesignMode)
                await LoadCapacityAsync();
        }

        private async void CapacityRefresh_Click(object sender, EventArgs e)
        {
            await LoadCapacityAsync();
        }

        private async Task LoadCapacityAsync()
        {
            if (!capacityRefresh.Enabled)
                return;

            capacityRefresh.Enabled = false;
            capacityNote.Text = "고정 드라이브와 연결 디스크를 조회하고 있습니다.";
            try
            {
                CapacitySnapshot snapshot = await Task.Run(() => StorageService.ReadCapacity());
                if (IsDisposed || Disposing)
                    return;

                CapacityTotals total = snapshot.Total;
                capacityGrid.Rows.Clear();
                foreach (DriveCapacity volume in snapshot.Volumes)
                {
                    capacityGrid.Rows.Add(volume.Name, volume.PhysicalDisk ?? Unavailable, volume.TotalBytes,
                        volume.UsedBytes, volume.FreeBytes, volume.UsedPercent);
                }
                aggregateBar.Value = total.UsedPercent.HasValue ? (int)Math.Round(total.UsedPercent.Value) : 0;
                aggregateText.Text = total.UsedPercent.HasValue
                    ? $"전체 {StorageService.FormatBytes(total.TotalBytes)}   사용 {StorageService.FormatBytes(total.UsedBytes)}   여유 {StorageService.FormatBytes(total.FreeBytes)}   ·   {Percent(total.UsedPercent)}"
                    : "전체 저장 공간 조회 불가";
                capacityNote.Text = "용량을 읽을 수 있는 고정 논리 드라이브를 합산합니다. 드라이브 문자가 없는 볼륨, 복구 파티션과 미할당 공간은 제외될 수 있습니다.\r\n"
                    + (snapshot.MappingAvailable
                        ? "RAID 및 Storage Spaces는 Windows가 보고하는 디스크만 표시할 수 있습니다."
                        : "Windows에서 디스크와 드라이브의 연결 정보를 받지 못했습니다.")
                    + (snapshot.UnavailableCount > 0
                        ? $" 용량 조회 불가 드라이브 {snapshot.UnavailableCount:N0}개."
                        : string.Empty);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                               exception is SecurityException)
            {
                if (!IsDisposed && !Disposing)
                    capacityNote.Text = "드라이브 조회에 실패했습니다. 연결 상태를 확인한 뒤 새로고침하세요.";
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    capacityRefresh.Enabled = true;
            }
        }

        private async void StorageTabs_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!DesignMode && !smartRequested && storageTabs.SelectedTab == smartTab)
                await LoadSmartAsync();
        }

        private async void SmartRefresh_Click(object sender, EventArgs e)
        {
            await LoadSmartAsync();
        }

        private async Task LoadSmartAsync()
        {
            if (!smartRefresh.Enabled)
                return;

            smartRequested = true;
            smartRefresh.Enabled = false;
            smartNote.Text = "디스크 상태를 조회하고 있습니다.";
            try
            {
                SmartSnapshot snapshot = await Task.Run(SmartService.Read);
                if (IsDisposed || Disposing)
                    return;

                smartGrid.Rows.Clear();
                foreach (SmartDisk disk in snapshot.Disks)
                {
                    int index = smartGrid.Rows.Add(disk.Model, disk.Media, disk.Bus, disk.SizeBytes,
                        disk.Health, disk.Operation);
                    smartGrid.Rows[index].Tag = disk;
                }
                smartNote.Text = snapshot.Status + " 정상 상태에서도 저장장치 고장이 발생할 수 있습니다.";
                UpdateSmartDetails();
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    smartRefresh.Enabled = true;
            }
        }

        private void SmartGrid_SelectionChanged(object sender, EventArgs e)
        {
            UpdateSmartDetails();
        }

        private void UpdateSmartDetails()
        {
            if (!(smartGrid.CurrentRow?.Tag is SmartDisk disk))
            {
                smartDetails.Text = "저장장치를 선택하면 조회 가능한 상세 정보가 표시됩니다.";
                return;
            }

            string remaining = disk.Wear.HasValue
                ? $"{Math.Max(0, 100 - disk.Wear.Value):N0}% (보고된 마모도 기준)"
                : Unavailable;
            string temperature = disk.Temperature.HasValue ? $"{disk.Temperature.Value:N0} °C" : Unavailable;
            string wear = disk.NvmeCriticalWarning.HasValue && disk.Wear == byte.MaxValue
                ? "254% 초과"
                : Counter(disk.Wear, "%");
            string errorSummary = disk.NvmeCriticalWarning.HasValue
                ? "미디어 오류 " + Counter(disk.NvmeMediaErrors) + "   |   오류 로그 항목 " + Counter(disk.NvmeErrorLogEntries)
                : "읽기 오류 " + Counter(disk.ReadErrors) + "   |   쓰기 오류 " + Counter(disk.WriteErrors);
            string warning = disk.NvmeCriticalWarning.HasValue
                ? "NVMe 경고 " + disk.NvmeWarning
                : "미교정 읽기 오류 " + Counter(disk.UncorrectedReadErrors) + "   |   미교정 쓰기 오류 " + Counter(disk.UncorrectedWriteErrors);
            smartDetails.Lines = new[]
            {
                disk.Model + " · " + disk.CounterStatus,
                "온도 " + temperature + "   |   누적 사용 " + Counter(disk.PowerOnHours, "시간"),
                "마모도 " + wear + "   |   추정 잔여 수명 " + remaining,
                errorSummary,
                warning,
                "상세 항목 제공 범위는 NVMe·SATA 장치, 드라이버 및 조회 권한에 따라 달라집니다."
            };
        }

        private void PickFolder_Click(object sender, EventArgs e)
        {
            if (Directory.Exists(scanPath.Text))
                folderPicker.SelectedPath = scanPath.Text;
            if (folderPicker.ShowDialog(this) == DialogResult.OK)
                scanPath.Text = folderPicker.SelectedPath;
        }

        private async void StartScan_Click(object sender, EventArgs e)
        {
            if (scanCancellation != null)
                return;
            string folder = scanPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(folder))
            {
                scanStatus.Text = "탐색할 드라이브나 폴더를 선택하세요.";
                scanPath.Focus();
                return;
            }

            long minimumBytes = (long)minimumSize.Value * 1024L * 1024L;
            scanGrid.DataSource = null;
            var cancellation = new CancellationTokenSource();
            scanCancellation = cancellation;
            SetScanning(true);
            scanStatus.Text = "폴더를 탐색하고 있습니다.";
            var progress = new Progress<FileScanProgress>(reading =>
            {
                if (scanCancellation == cancellation && !cancellation.IsCancellationRequested &&
                    !IsDisposed && !Disposing)
                {
                    scanStatus.Text = "탐색 중 · " + ScanCounts(reading);
                }
            });

            try
            {
                FileScanResult result = await Task.Run(
                    () => FileScanService.Scan(folder, minimumBytes, cancellation.Token, progress), cancellation.Token);
                DataTable table = await Task.Run(() => ScanTable(result, cancellation.Token), cancellation.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                if (!IsDisposed && !Disposing)
                {
                    scanGrid.DataSource = table.DefaultView;
                    scanGrid.Columns["Bytes"].HeaderCell.SortGlyphDirection = SortOrder.Descending;
                    scanStatus.Text = "탐색 완료 · " + ScanCounts(result.Progress);
                }
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed && !Disposing)
                    scanStatus.Text = "탐색이 취소되었습니다.";
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                                               exception is ArgumentException || exception is NotSupportedException ||
                                               exception is SecurityException)
            {
                if (!IsDisposed && !Disposing)
                    scanStatus.Text = "폴더를 탐색할 수 없습니다. " + exception.Message;
            }
            finally
            {
                scanCancellation = null;
                cancellation.Dispose();
                if (!IsDisposed && !Disposing)
                    SetScanning(false);
            }
        }

        private void CancelScan_Click(object sender, EventArgs e)
        {
            scanCancellation?.Cancel();
            cancelScan.Enabled = false;
            scanStatus.Text = "탐색을 취소하고 있습니다.";
        }

        private void SetScanning(bool scanning)
        {
            scanPath.ReadOnly = scanning;
            pickFolder.Enabled = !scanning;
            minimumSize.Enabled = !scanning;
            startScan.Enabled = !scanning;
            cancelScan.Enabled = scanning;
            scanProgress.Style = scanning ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        }

        private static DataTable ScanTable(FileScanResult result, CancellationToken token)
        {
            var table = new DataTable { Locale = CultureInfo.CurrentCulture };
            table.Columns.Add("Name", typeof(string));
            table.Columns.Add("FullPath", typeof(string));
            table.Columns.Add("Bytes", typeof(long));
            table.BeginLoadData();
            foreach (ScannedFile file in result.Files)
            {
                token.ThrowIfCancellationRequested();
                table.Rows.Add(file.Name, file.FullPath, file.Bytes);
            }
            table.EndLoadData();
            table.DefaultView.Sort = "Bytes DESC";
            return table;
        }

        private static string ScanCounts(FileScanProgress progress)
        {
            return $"폴더 {progress.VisitedFolders:N0}개   파일 {progress.VisitedFiles:N0}개   결과 {progress.Matches:N0}개   연결 지점 제외 {progress.SkippedEntries:N0}개   읽기 오류 {progress.Errors:N0}개";
        }

        private static string Counter(ulong? value, string unit = "")
        {
            return value.HasValue ? value.Value.ToString("N0", CultureInfo.CurrentCulture) + unit : Unavailable;
        }

        private static string Percent(double? value)
        {
            return value.HasValue ? value.Value.ToString("N1", CultureInfo.CurrentCulture) + "%" : Unavailable;
        }

        private static void ConfigureGrid(DataGridView grid)
        {
            View.StyleGrid(grid);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        private static DataGridViewTextBoxColumn Column(string name, string header, float weight, Type type = null)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = name,
                Name = name,
                HeaderText = header,
                FillWeight = weight,
                MinimumWidth = weight >= 100 ? 90 : 59,
                ValueType = type ?? typeof(string),
                SortMode = DataGridViewColumnSortMode.Automatic
            };
        }

        private void FormatCapacityCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string name = capacityGrid.Columns[e.ColumnIndex].Name;
            if (name == "Total" || name == "Free" || name == "Used")
                FormatBytes(e);
            else if (name == "Usage")
            {
                e.Value = Percent(e.Value as double?);
                e.FormattingApplied = true;
            }
        }

        private void FormatSmartCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string name = smartGrid.Columns[e.ColumnIndex].Name;
            if (name == "Size")
                FormatBytes(e);
            else if (name == "Health")
            {
                if (Equals(e.Value, "정상")) e.CellStyle.ForeColor = Color.DarkGreen;
                if (Equals(e.Value, "주의")) e.CellStyle.ForeColor = Color.SaddleBrown;
                if (Equals(e.Value, "오류")) e.CellStyle.ForeColor = Color.Firebrick;
            }
        }

        private void FormatScanCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (scanGrid.Columns[e.ColumnIndex].Name == "Bytes")
                FormatBytes(e);
        }

        private static void FormatBytes(DataGridViewCellFormattingEventArgs e)
        {
            e.Value = StorageService.FormatBytes(e.Value as long?);
            e.FormattingApplied = true;
        }

        private void CapacityGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != capacityGrid.Columns["Usage"]?.Index || !(e.Value is double use))
                return;

            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.ContentForeground);
            Rectangle bar = Rectangle.Inflate(e.CellBounds, -5, -4);
            if (bar.Width <= 0 || bar.Height <= 0)
                return;
            using (var track = new SolidBrush(Color.FromArgb(230, 236, 240)))
            using (var fill = new SolidBrush(use >= 95 ? Color.LightCoral : use >= 85 ? Color.PeachPuff : Color.LightBlue))
            {
                e.Graphics.FillRectangle(track, bar);
                e.Graphics.FillRectangle(fill, bar.X, bar.Y, (int)Math.Round(bar.Width * use / 100), bar.Height);
            }
            TextRenderer.DrawText(e.Graphics, Percent(use), e.CellStyle.Font, bar, Color.FromArgb(20, 39, 51),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            e.Handled = true;
        }
    }
}
