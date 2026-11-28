using System;
using System.Drawing;
using System.Windows.Forms;

namespace PCCare
{
    internal static class View
    {
        internal static readonly Color Background = Color.FromArgb(243, 247, 251);
        internal static readonly Color Ink = Color.FromArgb(24, 40, 61);
        internal static readonly Color Muted = Color.FromArgb(72, 95, 120);
        internal static readonly Color Blue = Color.FromArgb(19, 100, 158);
        internal static readonly Color Green = Color.FromArgb(16, 109, 89);
        internal static readonly Color Warning = Color.FromArgb(146, 74, 14);
        internal static readonly Color Error = Color.FromArgb(160, 49, 44);

        internal static TableLayoutPanel Page(UserControl page, string title)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, Padding = new Padding(20, 14, 20, 18), BackColor = Background,
                ColumnCount = 1, RowCount = 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            var heading = new Label
            {
                Text = title, AutoSize = true, ForeColor = Ink, Margin = new Padding(0, 0, 0, 9),
                Font = new Font("맑은 고딕", 19F, FontStyle.Bold)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(heading, 0, 0);
            page.BackColor = Background;
            page.Controls.Add(layout);
            return layout;
        }

        internal static void AddRow(TableLayoutPanel layout, Control control, SizeType type = SizeType.AutoSize, float amount = 0)
        {
            int row = layout.Controls.Count;
            layout.RowCount = row + 1;
            layout.RowStyles.Add(new RowStyle(type, amount));
            layout.Controls.Add(control, 0, row);
        }

        internal static FlowLayoutPanel Bar()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 1, 0, 5) };
        }

        internal static Button Button(string label, EventHandler click)
        {
            var button = new Button { AutoSize = true, Text = label, Padding = new Padding(8, 0, 8, 0), Height = 31 };
            button.Click += click;
            return button;
        }

        internal static Label Note(string text = "")
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 3, 0, 7) };
        }

        internal static DataGridView Grid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None, RowHeadersVisible = false, RowTemplate = { Height = 28 },
                MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                Margin = new Padding(0)
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(229, 238, 247);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 252);
            grid.DefaultCellStyle.NullValue = "조회 불가";
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(207, 229, 246);
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            return grid;
        }

        internal static void Column(DataGridView grid, string title, int width, Type type = null, string format = null, bool fill = false)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = title, Width = width, MinimumWidth = 58,
                SortMode = DataGridViewColumnSortMode.Automatic, ValueType = type ?? typeof(string),
                AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None
            };
            if (format != null)
                column.DefaultCellStyle.Format = format;
            grid.Columns.Add(column);
        }
    }
}
