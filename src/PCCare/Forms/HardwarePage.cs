using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCCare
{
    public sealed class HardwarePage : UserControl
    {
        private readonly DataGridView grid = View.Grid();
        private readonly Label status = View.Note();
        private readonly Button refresh;
        private bool loading;

        public HardwarePage()
        {
            var page = View.Page(this, "하드웨어");
            refresh = View.Button("새로고침", Read);
            var bar = View.Bar();
            bar.Controls.Add(refresh);
            View.AddRow(page, bar);
            View.AddRow(page, status);
            View.Column(grid, "구분", 118);
            View.Column(grid, "이름", 300);
            View.Column(grid, "사양", 280, fill: true);
            View.AddRow(page, grid, SizeType.Percent, 100);
            Load += Read;
        }

        private async void Read(object sender, EventArgs e)
        {
            if (loading || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;
            loading = true;
            refresh.Enabled = false;
            status.Text = "Windows 하드웨어 사양을 조회 중입니다.";
            try
            {
                var rows = await Task.Run(() => new HardwareService().Read());
                if (IsDisposed)
                    return;
                grid.Rows.Clear();
                foreach (HardwareItem item in rows)
                    grid.Rows.Add(item.Category, item.Name, item.Details);
                status.Text = $"{rows.Count}개 항목  ·  Windows 장치 보고값";
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException || ex is UnauthorizedAccessException)
            {
                if (!IsDisposed)
                    status.Text = "하드웨어 정보를 조회하지 못했습니다.";
            }
            finally
            {
                loading = false;
                if (!IsDisposed)
                    refresh.Enabled = true;
            }
        }
    }
}
