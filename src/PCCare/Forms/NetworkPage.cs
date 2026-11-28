using System;
using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PCCare
{
    public sealed class NetworkPage : UserControl
    {
        private readonly DataGridView grid = View.Grid();
        private readonly Label status = View.Note();
        private readonly Button refresh;
        private bool loading;

        public NetworkPage()
        {
            var page = View.Page(this, "네트워크");
            var bar = View.Bar();
            refresh = View.Button("새로고침", Read);
            bar.Controls.Add(refresh);
            View.AddRow(page, bar);
            View.AddRow(page, View.Note("Windows가 보고한 어댑터 연결 상태입니다. 인터넷 접속 여부는 별도 확인이 필요합니다."));
            View.AddRow(page, status);
            View.Column(grid, "어댑터", 151);
            View.Column(grid, "종류", 134);
            View.Column(grid, "연결 상태", 110);
            View.Column(grid, "IPv4", 158);
            View.Column(grid, "IPv6", 200);
            View.Column(grid, "링크 Mbps", 101, typeof(double), "N1");
            View.Column(grid, "송신 MiB", 100, typeof(double), "N1");
            View.Column(grid, "수신 MiB", 100, typeof(double), "N1");
            View.AddRow(page, grid, SizeType.Percent, 100);
            Load += Read;
        }

        private async void Read(object sender, EventArgs e)
        {
            if (loading || LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;
            loading = true;
            refresh.Enabled = false;
            status.Text = "네트워크 어댑터를 조회 중입니다.";
            try
            {
                var rows = await Task.Run(() => new NetworkService().Read());
                if (IsDisposed)
                    return;
                grid.Rows.Clear();
                foreach (NetworkItem row in rows)
                    grid.Rows.Add(row.Name, row.Kind, row.Status, row.IPv4, row.IPv6, row.Speed / 1000000d, row.Sent / 1048576d, row.Received / 1048576d);
                status.Text = $"어댑터 {rows.Count}개";
            }
            catch (NetworkInformationException)
            {
                if (!IsDisposed)
                    status.Text = "네트워크 정보를 조회하지 못했습니다.";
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
