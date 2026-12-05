using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using PCCare.Models;

namespace PCCare.Database
{
    // 수업의 ADO.NET CRUD 방식으로 장애 기록을 저장한다.
    // AI 도움: SQL 매개변수 연결과 행 버전을 이용한 수정·삭제 충돌 처리를 구현했다.
    public sealed class IssueRepository
    {
        private readonly string connectionString;

        public IssueRepository()
            : this(ConfigurationManager.ConnectionStrings["PCCare"]?.ConnectionString)
        {
        }

        public IssueRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("PCCare 연결 문자열을 설정하세요.");

            this.connectionString = connectionString;
        }

        public List<Issue> Search(string keyword, string category, string status)
        {
            const string query = @"
SELECT Id, Title, Category, OccurredAt, Symptoms, RelatedEvent, SuspectedCause,
       Resolution, Status, ResolvedAt, CreatedAt, UpdatedAt, RowVersion
FROM dbo.Issues
WHERE (@Category IS NULL OR Category = @Category)
  AND (@Status IS NULL OR Status = @Status)
  AND (@Keyword = N'' OR CHARINDEX(@Keyword, Title) > 0 OR CHARINDEX(@Keyword, Symptoms) > 0
       OR CHARINDEX(@Keyword, RelatedEvent) > 0 OR CHARINDEX(@Keyword, SuspectedCause) > 0
       OR CHARINDEX(@Keyword, Resolution) > 0)
ORDER BY OccurredAt DESC, Id DESC;";

            var issues = new List<Issue>();
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                AddText(command, "@Keyword", 200, keyword ?? string.Empty);
                AddText(command, "@Category", 30, category);
                AddText(command, "@Status", 20, status);
                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        issues.Add(new Issue
                        {
                            Id = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Category = reader.GetString(2),
                            OccurredAt = reader.GetDateTime(3),
                            Symptoms = reader.GetString(4),
                            RelatedEvent = reader.GetString(5),
                            SuspectedCause = reader.GetString(6),
                            Resolution = reader.GetString(7),
                            Status = reader.GetString(8),
                            ResolvedAt = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9),
                            CreatedAt = reader.GetDateTime(10),
                            UpdatedAt = reader.GetDateTime(11),
                            RowVersion = (byte[])reader.GetValue(12)
                        });
                    }
                }
            }

            return issues;
        }

        public int Insert(Issue issue)
        {
            const string query = @"
INSERT INTO dbo.Issues (Title, Category, OccurredAt, Symptoms, RelatedEvent, SuspectedCause,
                        Resolution, Status, ResolvedAt)
OUTPUT INSERTED.Id
VALUES (@Title, @Category, @OccurredAt, @Symptoms, @RelatedEvent, @SuspectedCause,
        @Resolution, @Status, @ResolvedAt);";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                AddIssueParameters(command, issue);
                connection.Open();
                return (int)command.ExecuteScalar();
            }
        }

        public void Update(Issue issue)
        {
            const string query = @"
UPDATE dbo.Issues
SET Title = @Title, Category = @Category, OccurredAt = @OccurredAt, Symptoms = @Symptoms,
    RelatedEvent = @RelatedEvent, SuspectedCause = @SuspectedCause, Resolution = @Resolution,
    Status = @Status, ResolvedAt = @ResolvedAt, UpdatedAt = SYSDATETIME()
WHERE Id = @Id AND RowVersion = @RowVersion;";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                AddIssueParameters(command, issue);
                ExecuteWithVersionCheck(command, issue);
            }
        }

        public void Delete(Issue issue)
        {
            const string query = "DELETE FROM dbo.Issues WHERE Id = @Id AND RowVersion = @RowVersion;";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
                ExecuteWithVersionCheck(command, issue);
        }

        private static void ExecuteWithVersionCheck(SqlCommand command, Issue issue)
        {
            command.Parameters.Add("@Id", SqlDbType.Int).Value = issue.Id;
            command.Parameters.Add("@RowVersion", SqlDbType.Binary, 8).Value = issue.RowVersion;
            command.Connection.Open();
            if (command.ExecuteNonQuery() != 1)
                throw new DBConcurrencyException("다른 작업에서 이 기록을 변경하거나 삭제했습니다.");
        }

        private static void AddIssueParameters(SqlCommand command, Issue issue)
        {
            AddText(command, "@Title", 160, issue.Title);
            AddText(command, "@Category", 30, issue.Category);
            AddText(command, "@Symptoms", 4000, issue.Symptoms ?? string.Empty);
            AddText(command, "@RelatedEvent", 4000, issue.RelatedEvent ?? string.Empty);
            AddText(command, "@SuspectedCause", 4000, issue.SuspectedCause ?? string.Empty);
            AddText(command, "@Resolution", 4000, issue.Resolution ?? string.Empty);
            AddText(command, "@Status", 20, issue.Status);
            command.Parameters.Add("@OccurredAt", SqlDbType.DateTime2).Value = issue.OccurredAt;
            DateTime? resolvedAt = issue.Status == Issue.ResolvedStatus ? issue.ResolvedAt : null;
            command.Parameters.Add("@ResolvedAt", SqlDbType.DateTime2).Value =
                (object)resolvedAt ?? DBNull.Value;
        }

        private static void AddText(SqlCommand command, string name, int length, string value)
        {
            command.Parameters.Add(name, SqlDbType.NVarChar, length).Value = (object)value ?? DBNull.Value;
        }
    }
}
