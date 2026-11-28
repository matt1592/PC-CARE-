using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using PCCare;

internal static class WinFormsChecks
{
    private static readonly Dictionary<string, string> Pages = new Dictionary<string, string>
    {
        { "대시보드", "DashboardPage" },
        { "하드웨어", "HardwarePage" },
        { "프로세스", "ProcessesPage" },
        { "저장장치", "StoragePage" },
        { "네트워크", "NetworkPage" },
        { "시스템 진단", "DiagnosticsPage" },
        { "장애 이력", "IssuePage" }
    };

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    [STAThread]
    private static int Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            using (var form = new MainForm())
            {
                form.Show();
                Require(form.Text == "PC CARE" && form.IsHandleCreated, "The main application window failed to open.");
                uint dpi = GetDpiForWindow(form.Handle);
                Console.WriteLine("Host window DPI: " + dpi);
                CheckDashboard(Open(form, "대시보드"));
                CheckProcesses(Open(form, "프로세스"));
                CheckDiagnostics(Open(form, "시스템 진단"));
                CheckDatabaseStatus(Open(form, "장애 이력"));
                CheckLayouts(form);
                if (dpi > 0 && dpi != 120)
                {
                    float factor = 120f / dpi;
                    form.Scale(new SizeF(factor, factor));
                    CheckMenusAtSize(form, form.MinimumSize);
                    Console.WriteLine("PASS programmatic 125% layout simulation; actual Windows DPI stayed unchanged");
                }
                form.Close();
            }
            Console.WriteLine("PASS Windows Forms close");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("FAIL Windows Forms " + exception.GetType().Name + ": " + exception.Message);
            return 1;
        }
    }

    private static UserControl Open(MainForm form, string menu)
    {
        var button = Descendants(form).OfType<Button>().FirstOrDefault(item =>
            item.Visible && item.Tag is string tag && int.TryParse(tag, out _) && item.Text == menu);
        Require(button != null && button.Enabled, "Menu unavailable: " + menu);
        button.PerformClick();
        Application.DoEvents();
        var pages = Descendants(form).OfType<UserControl>().Where(item =>
            item.Visible && Pages.ContainsValue(item.GetType().Name)).ToArray();
        Require(pages.Length == 1 && pages[0].GetType().Name == Pages[menu], "Menu opened an incorrect page: " + menu);
        return pages[0];
    }

    private static void CheckDashboard(UserControl page)
    {
        var charts = Descendants(page).OfType<Chart>().Where(chart => chart.Visible).ToArray();
        Require(charts.Length > 0, "Dashboard CPU/RAM graph was unavailable.");
        int SampleCount()
        {
            int count = 0;
            foreach (Chart chart in charts)
                foreach (Series series in chart.Series)
                    count += series.Points.Count(point => !point.IsEmpty);
            return count;
        }
        WaitUntil(() => SampleCount() >= 2, 12, "Dashboard did not draw live CPU/RAM samples.");
        int initial = SampleCount();
        WaitUntil(() => SampleCount() > initial, 12, "Dashboard stopped appending chart samples.");
        foreach (var chart in charts)
        {
            var axis = chart.ChartAreas[0].AxisX;
            double range = (DateTime.FromOADate(axis.Maximum) - DateTime.FromOADate(axis.Minimum)).TotalSeconds;
            Require(Math.Abs(range - 60) < 0.005, "Dashboard chart axis is not a 60-second window.");
        }
        Console.WriteLine("PASS F01/F02 dashboard charts contain live changing samples");
        WaitUntil(() => Descendants(page).OfType<Label>().Any(label => label.Text.StartsWith("온도  CPU")), 30,
            "Dashboard did not finish temperature probe/fallback.");
        var readings = Descendants(page).OfType<DataGridView>().Single(control => control.Visible).Rows
            .Cast<DataGridViewRow>().ToArray();
        Require(readings.All(row => row.Cells[3].Value is float value && value != 0 &&
            !float.IsInfinity(value) && !float.IsNaN(value)), "The dashboard showed an invalid or placeholder temperature.");
        var sensors = readings.Select(row => row.Cells[0].Value as string).ToArray();
        Console.WriteLine("F11 observed dashboard temperature rows (CPU/GPU): "
            + sensors.Count(kind => kind == "CPU") + "/" + sensors.Count(kind => kind == "GPU"));
    }

    private static void CheckDiagnostics(UserControl page)
    {
        var mode = Descendants(page).OfType<ComboBox>().Single(item => item.AccessibleName == "조회 종류");
        var button = Descendants(page).OfType<Button>().Single(item => item.Text == "조회");
        WaitUntil(() => button.Enabled, 30, "The diagnostic log query did not finish.");
        mode.SelectedIndex = 1;
        button.PerformClick();
        WaitUntil(() => button.Enabled, 30, "The shutdown log query did not finish.");
        Require(Descendants(page).OfType<Label>().Any(item => item.Text.Contains("관련 이벤트 후보")
            && item.Text.Contains("묶음")), "The shutdown view did not distinguish record and group counts.");
        Console.WriteLine("PASS F06/F07 diagnostic page and shutdown event count labels");
    }

    private static void CheckProcesses(UserControl page)
    {
        var grid = Descendants(page).OfType<DataGridView>().Single(control => control.Visible);
        var search = Descendants(page).OfType<TextBox>().Single(control => control.Visible);
        WaitUntil(() => grid.Rows.Count > 0, 15, "The process table did not load.");

        const string missing = "pc-care-qa-process-name-does-not-exist";
        search.Text = missing;
        WaitUntil(() => grid.Rows.Count == 0, 10, "Process search still showed unrelated rows.");
        search.Text = string.Empty;
        WaitUntil(() => grid.Rows.Count > 0, 10, "Clearing the process search did not restore rows.");
        var pidColumn = grid.Columns.Cast<DataGridViewColumn>().Single(column => column.HeaderText == "PID");
        grid.Sort(pidColumn, ListSortDirection.Ascending);
        var ascending = grid.Rows.Cast<DataGridViewRow>().Select(row => (int)row.Cells[pidColumn.Index].Value).ToArray();
        Require(ascending.SequenceEqual(ascending.OrderBy(pid => pid)), "Grid did not sort the PID column numerically.");
        grid.Sort(pidColumn, ListSortDirection.Descending);
        Require(grid.Rows.Cast<DataGridViewRow>().Select(row => (int)row.Cells[pidColumn.Index].Value)
            .SequenceEqual(ascending.Reverse()), "Grid could not reverse the PID ordering.");
        Console.WriteLine("PASS F04 process grid load, search, reset, and numeric sorting");
    }

    private static void CheckDatabaseStatus(UserControl page)
    {
        string status = null;
        WaitUntil(() =>
        {
            status = Descendants(page).OfType<Label>().Where(label => label.Visible).Select(label => label.Text)
                .FirstOrDefault(text => text.Contains("연결하지 못했습니다") || text.Contains("검색 결과"));
            return status != null;
        }, 15, "The database page did not report a connection or fallback result.");
        Console.WriteLine(status.Contains("연결하지 못했습니다")
            ? "PASS DB connection failure is presented while the app remains responsive"
            : "PASS database page displayed query results");
        if (Environment.GetEnvironmentVariable("PCCARE_EXPECT_DB_FAILURE") == "1")
            Require(status.Contains("연결하지 못했습니다"), "The simulated connection failure was not displayed.");
    }

    private static void CheckLayouts(MainForm form)
    {
        var initialSizes = new[] { form.Size, form.MinimumSize };
        foreach (Size size in initialSizes)
            CheckMenusAtSize(form, size);
        int actualPages = Descendants(form).OfType<UserControl>().Count(item => Pages.ContainsValue(item.GetType().Name));
        Require(actualPages == Pages.Count, "A repeat navigation did not reuse the expected page instances.");
        Console.WriteLine("PASS all seven menus twice, default and minimum window sizes, unique cached page instances");
    }

    private static void CheckMenusAtSize(MainForm form, Size size)
    {
        form.Size = size;
        foreach (string menu in Pages.Keys)
        {
            var page = Open(form, menu);
            form.PerformLayout();
            Require(page.ClientSize.Width >= 500 && page.ClientSize.Height >= 400, "Content region collapsed: " + menu);
            var button = Descendants(form).OfType<Button>().First(item => item.Visible && item.Text == menu);
            var position = form.PointToClient(button.PointToScreen(Point.Empty));
            Require(form.ClientRectangle.Contains(new Rectangle(position, button.ClientSize)), "Menu was clipped: " + menu);
        }
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control nested in Descendants(child))
                yield return nested;
        }
    }

    private static void WaitUntil(Func<bool> ready, int seconds, string error)
    {
        var timer = Stopwatch.StartNew();
        do
        {
            Application.DoEvents();
            if (ready()) return;
            Thread.Sleep(30);
        } while (timer.Elapsed.TotalSeconds < seconds);
        throw new InvalidOperationException(error);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
