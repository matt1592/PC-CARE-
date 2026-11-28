using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCCare
{
    public sealed class ProcessesPage : UserControl
    {
        private readonly DataGridView grid = View.Grid();
        private readonly TextBox search = new TextBox { Width = 236, AccessibleName = "프로세스 검색" };
        private readonly Label status = View.Note();
        private readonly Label most = View.Note();
        private readonly Button refresh;
        private List<ProcessItem> rows = new List<ProcessItem>();
        private bool loading;

        public ProcessesPage()
        {
            var page = View.Page(this, "프로세스");
            var bar = View.Bar();
            bar.Controls.Add(View.Note("이름 · PID · 경로"));
            bar.Controls.Add(search);
            refresh = View.Button("새로고침", Read);
            bar.Controls.Add(refresh);
            View.AddRow(page, bar);
            View.AddRow(page, View.Note("Working Set의 공유 메모리로 인해 프로세스별 사용량 합계와 전체 RAM 사용량에 차이가 있을 수 있습니다."));
            View.AddRow(page, most);
            View.AddRow(page, status);
            View.Column(grid, "프로세스 이름", 180);
            View.Column(grid, "PID", 75, typeof(int));
            View.Column(grid, "메모리 MiB", 108, typeof(double), "N1");
            View.Column(grid, "RAM 비율 %", 110, typeof(double), "N2");
            View.Column(grid, "실행 경로", 280, fill: true);
            View.AddRow(page, grid, SizeType.Percent, 100);
            search.TextChanged += (sender, e) => Render();
            Load += Read;
        }

        private async void Read(object sender, EventArgs e)
        {
            if (loading || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;
            loading = true;
            refresh.Enabled = false;
            status.Text = "실행 중인 프로세스를 조회 중입니다.";
            try
            {
                rows = await Task.Run(() => new ProcessService().Read());
                if (!IsDisposed)
                {
                    most.MaximumSize = new System.Drawing.Size(Math.Max(260, grid.Width), 0);
                    most.Text = "메모리 상위 3개  ·  " + string.Join("  /  ", rows.Where(p => p.WorkingSetBytes.HasValue)
                        .Take(3).Select(p => $"{p.Name} {p.WorkingSetBytes / 1048576d:N1} MiB"));
                    Render();
                }
            }
            catch (Win32Exception)
            {
                if (!IsDisposed)
                    status.Text = "프로세스 목록을 조회하지 못했습니다.";
            }
            finally
            {
                loading = false;
                if (!IsDisposed)
                    refresh.Enabled = true;
            }
        }

        private void Render()
        {
            string term = search.Text.Trim();
            grid.Rows.Clear();
            foreach (ProcessItem row in rows.Where(p => Match(p.Name, term) || Match(p.Pid.ToString(), term) || Match(p.Path, term)))
                grid.Rows.Add(row.Name, row.Pid, row.WorkingSetBytes / 1048576d, row.PhysicalMemoryPercent, row.Path);
            grid.Sort(grid.Columns[2], ListSortDirection.Descending);
            status.Text = $"검색 결과 {grid.Rows.Count}개 / 전체 {rows.Count}개";
        }

        private static bool Match(string value, string term) => value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
