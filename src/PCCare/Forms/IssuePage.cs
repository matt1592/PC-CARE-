using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;
using PCCare.Database;
using PCCare.Models;

namespace PCCare.Forms
{
    public partial class IssuePage : UserControl
    {
        internal static readonly string[] Categories =
        {
            "시스템", "응용 프로그램", "저장장치", "네트워크", "하드웨어", "기타"
        };

        internal static readonly string[] Statuses = { "접수", "처리 중", Issue.ResolvedStatus };

        private bool busy;
        private bool opened;
        private bool connected;

        public IssuePage()
        {
            InitializeComponent();
            View.StyleGrid(grid);
            View.StyleButton(searchButton);
            View.StyleButton(addButton);
            View.StyleButton(editButton);
            View.StyleButton(deleteButton);
            categoryFilter.Items.Add("전체 유형");
            categoryFilter.Items.AddRange(Categories);
            categoryFilter.SelectedIndex = 0;
            statusFilter.Items.Add("전체 상태");
            statusFilter.Items.AddRange(Statuses);
            statusFilter.SelectedIndex = 0;
            InitializeColumns();
            UpdateButtons();
        }

        private async void StartWhenVisible(object sender, EventArgs e)
        {
            if (DesignMode || !Visible || !IsHandleCreated || opened)
                return;

            opened = true;
            await ReadIssuesAsync();
        }

        private async void SearchClicked(object sender, EventArgs e)
        {
            await ReadIssuesAsync();
        }

        private async void KeywordKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;

            e.SuppressKeyPress = true;
            await ReadIssuesAsync();
        }

        private async void AddClicked(object sender, EventArgs e)
        {
            await EditAsync(null);
        }

        private async void EditClicked(object sender, EventArgs e)
        {
            if (SelectedIssue != null)
                await EditAsync(SelectedIssue);
        }

        private async void DeleteClicked(object sender, EventArgs e)
        {
            Issue issue = SelectedIssue;
            if (issue == null || busy ||
                MessageBox.Show(this, "선택한 장애 기록을 삭제할까요?", "장애 기록 삭제",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
                    != DialogResult.Yes)
                return;

            await ReadIssuesAsync(repository => repository.Delete(issue), "삭제했습니다.");
        }

        private async void GridDoubleClicked(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && SelectedIssue != null)
                await EditAsync(SelectedIssue);
        }

        private void SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private async Task EditAsync(Issue issue)
        {
            if (busy || !connected)
                return;

            using (var dialog = new IssueEditor(issue))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                Issue edited = dialog.Value;
                if (issue == null)
                    await ReadIssuesAsync(repository => repository.Insert(edited), "등록했습니다.");
                else
                    await ReadIssuesAsync(repository => repository.Update(edited), "수정했습니다.");
            }
        }

        private async Task ReadIssuesAsync(Action<IssueRepository> change = null, string resultText = null)
        {
            if (busy)
                return;

            string keyword = keywordBox.Text.Trim();
            string category = categoryFilter.SelectedIndex > 0 ? (string)categoryFilter.SelectedItem : null;
            string status = statusFilter.SelectedIndex > 0 ? (string)statusFilter.SelectedItem : null;
            bool saved = false;
            busy = true;
            feedbackLabel.Text = change == null ? "장애 기록을 조회하는 중입니다." : "장애 기록을 반영하는 중입니다.";
            UpdateButtons();

            try
            {
                List<Issue> issues = await Task.Run(() =>
                {
                    var repository = new IssueRepository();
                    if (change != null)
                    {
                        change(repository);
                        saved = true;
                    }

                    return repository.Search(keyword, category, status);
                });

                if (IsDisposed)
                    return;

                grid.DataSource = issues;
                connected = true;
                feedbackLabel.Text = string.IsNullOrEmpty(resultText)
                    ? $"검색 결과 {issues.Count:N0}건"
                    : $"{resultText} 현재 검색 결과 {issues.Count:N0}건";
            }
            catch (DBConcurrencyException error)
            {
                if (!IsDisposed)
                {
                    connected = false;
                    feedbackLabel.Text = error.Message + " 변경 내용은 반영되지 않았습니다. 검색을 다시 실행해 주세요.";
                    MessageBox.Show(this, feedbackLabel.Text, "장애 기록 충돌",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception error) when (error is SqlException || error is ConfigurationErrorsException ||
                                          error is ArgumentException || error is InvalidOperationException || error is TypeInitializationException)
            {
                if (!IsDisposed)
                {
                    connected = false;
                    feedbackLabel.Text = saved
                        ? $"{resultText} 목록을 다시 읽지 못했습니다. 검색을 다시 실행해 주세요."
                        : "장애 이력에 연결하지 못했습니다. SQL Server 실행 여부와 PCCare 설정을 확인하세요.";
                }
            }
            finally
            {
                busy = false;
                if (!IsDisposed)
                    UpdateButtons();
            }
        }

        private Issue SelectedIssue => grid.CurrentRow?.DataBoundItem as Issue;

        private void UpdateButtons()
        {
            searchButton.Enabled = !busy;
            keywordBox.Enabled = !busy;
            categoryFilter.Enabled = !busy;
            statusFilter.Enabled = !busy;
            addButton.Enabled = connected && !busy;
            editButton.Enabled = connected && !busy && SelectedIssue != null;
            deleteButton.Enabled = editButton.Enabled;
        }

        private void InitializeColumns()
        {
            grid.Columns.Add(Column("번호", nameof(Issue.Id), 58));
            var title = Column("제목", nameof(Issue.Title), 140);
            title.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            title.MinimumWidth = 120;
            grid.Columns.Add(title);
            grid.Columns.Add(Column("유형", nameof(Issue.Category), 106));
            grid.Columns.Add(Column("상태", nameof(Issue.Status), 76));
            grid.Columns.Add(Column("발생 일시", nameof(Issue.OccurredAt), 139, "yyyy-MM-dd HH:mm"));
            grid.Columns.Add(Column("해결 일시", nameof(Issue.ResolvedAt), 139, "yyyy-MM-dd HH:mm"));
        }

        private static DataGridViewTextBoxColumn Column(string label, string property, int width,
            string format = null)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = label,
                DataPropertyName = property,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            if (format != null)
            {
                column.DefaultCellStyle.Format = format;
                column.DefaultCellStyle.NullValue = "—";
            }

            return column;
        }
    }
}
