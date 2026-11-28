using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCCare
{
    public sealed class DiagnosticsPage : UserControl
    {
        private readonly DateTimePicker from = DateField(DateTime.Today.AddDays(-7));
        private readonly DateTimePicker to = DateField(DateTime.Today);
        private readonly ComboBox mode = Options("오류 및 경고", "비정상 종료");
        private readonly ComboBox channel = Options("전체 로그", "System", "Application");
        private readonly ComboBox severity = Options("전체 유형", "치명적", "오류", "경고");
        private readonly Label status = View.Note();
        private readonly Label guidance = View.Note();
        private readonly DataGridView grid = View.Grid();
        private readonly TextBox detail = new TextBox
        {
            Dock = DockStyle.Fill, ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White, AccessibleName = "선택 이벤트 상세 설명 및 진단 안내"
        };
        private readonly Button search;
        private bool querying;

        public DiagnosticsPage()
        {
            var page = View.Page(this, "시스템 진단");
            var types = View.Bar();
            mode.AccessibleName = "조회 종류";
            channel.AccessibleName = "로그 종류";
            severity.AccessibleName = "이벤트 유형";
            types.Controls.AddRange(new Control[] { mode, channel, severity });
            View.AddRow(page, types);
            var dates = View.Bar();
            from.AccessibleName = "시작 날짜";
            to.AccessibleName = "종료 날짜";
            search = View.Button("조회", Read);
            dates.Controls.AddRange(new Control[] { View.Note("시작일"), from, View.Note("종료일"), to, search });
            View.AddRow(page, dates);
            View.AddRow(page, guidance);
            View.AddRow(page, status);
            View.Column(grid, "기록 시각", 154, typeof(DateTime), "yyyy-MM-dd HH:mm:ss");
            View.Column(grid, "로그", 91);
            View.Column(grid, "유형", 83);
            View.Column(grid, "공급자", 215, fill: true);
            View.Column(grid, "ID", 70, typeof(int));
            View.Column(grid, "관련 묶음", 93, typeof(int));
            View.AddRow(page, grid, SizeType.Percent, 68);
            View.AddRow(page, detail, SizeType.Percent, 32);

            grid.SelectionChanged += ShowDetails;
            mode.SelectedIndexChanged += (sender, e) => SetMode();
            SetMode();
            Load += Read;
        }

        private static DateTimePicker DateField(DateTime value) =>
            new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 133, Value = value };

        private static ComboBox Options(params string[] items)
        {
            var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            box.Items.AddRange(items);
            box.SelectedIndex = 0;
            return box;
        }

        private void SetMode()
        {
            bool shutdown = mode.SelectedIndex == 1;
            channel.Enabled = severity.Enabled = !querying && !shutdown;
            guidance.Text = shutdown ? "같은 재시작의 관련 이벤트는 시각과 종류로 묶습니다. 묶음 수는 장애 확정 횟수와 다를 수 있습니다."
                : "최신 300개 기록까지 표시합니다. 상세 설명과 주변 이벤트를 함께 확인하세요.";
        }

        private async void Read(object sender, EventArgs e)
        {
            if (querying || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;
            DateTime begin = from.Value.Date, endDate = to.Value.Date;
            if (endDate < begin || (endDate - begin).TotalDays >= 90)
            {
                status.Text = "시작일과 종료일을 확인하세요. 한 번에 최대 90일까지 조회할 수 있습니다.";
                status.ForeColor = View.Warning;
                return;
            }

            querying = true;
            mode.Enabled = search.Enabled = from.Enabled = to.Enabled = false;
            SetMode();
            status.ForeColor = View.Muted;
            status.Text = "이벤트 로그를 조회 중입니다.";
            grid.Rows.Clear();
            detail.Clear();
            bool shutdown = mode.SelectedIndex == 1;
            string selectedChannel = channel.SelectedIndex == 0 ? null : channel.Text;
            int? selectedLevel = severity.SelectedIndex == 0 ? (int?)null : severity.SelectedIndex;
            DateTime end = endDate.AddDays(1).AddMilliseconds(-1);
            try
            {
                EventResults result = await Task.Run(() => new EventLogService().Read(begin, end, shutdown, selectedChannel, selectedLevel));
                if (IsDisposed)
                    return;

                List<ShutdownGroup> groups = shutdown ? EventLogService.GroupShutdown(result.Events) : null;
                var groupNumbers = new Dictionary<WindowsEvent, int>();
                if (groups != null)
                    for (int i = 0; i < groups.Count; i++)
                        foreach (WindowsEvent item in groups[i].Events)
                            groupNumbers[item] = i + 1;

                grid.Columns[5].Visible = shutdown;
                foreach (WindowsEvent row in result.Events)
                {
                    int index = grid.Rows.Add(row.LocalTime, row.Channel, row.Severity, row.Provider, row.Id,
                        groupNumbers.TryGetValue(row, out int number) ? (int?)number : null);
                    grid.Rows[index].Tag = row;
                    grid.Rows[index].Cells[2].Style.ForeColor = row.Level == 1 || row.Level == 2 ? View.Error :
                        row.Level == 3 ? View.Warning : View.Muted;
                }
                status.Text = $"기록 {result.Events.Count}건" + (groups == null ? "" : $"  ·  관련 이벤트 후보 {groups.Count}묶음") +
                    (result.Limited ? "  ·  최신 300건만 표시" : "") +
                    (result.ReadFailures.Count > 0 ? "  ·  " + string.Join(" / ", result.ReadFailures) : "");
                status.ForeColor = result.ReadFailures.Count > 0 ? View.Warning : View.Muted;
                ShowDetails(this, EventArgs.Empty);
            }
            finally
            {
                querying = false;
                if (!IsDisposed)
                {
                    mode.Enabled = search.Enabled = from.Enabled = to.Enabled = true;
                    SetMode();
                }
            }
        }

        private void ShowDetails(object sender, EventArgs e)
        {
            WindowsEvent row = grid.CurrentRow?.Tag as WindowsEvent;
            detail.Text = row == null ? "" : row.Provider + " · " + row.Id + Environment.NewLine + row.Hint +
                Environment.NewLine + Environment.NewLine + row.Message;
        }
    }
}
