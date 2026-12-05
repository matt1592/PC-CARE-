using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Security;

namespace PCCare
{
    public sealed class WindowsEvent
    {
        public DateTime? LocalTime { get; set; }
        public string Provider { get; set; }
        public string Channel { get; set; }
        public int Id { get; set; }
        public int? Level { get; set; }
        public string Message { get; set; }
        public long? RecordId { get; set; }
        public string Severity => Level == 1 ? "치명적" : Level == 2 ? "오류" : Level == 3 ? "경고" : "정보";
        public string Hint => EventLogService.Explain(this);
    }

    public sealed class ShutdownGroup
    {
        public List<WindowsEvent> Events { get; } = new List<WindowsEvent>();
        public DateTime? Start => Events.FirstOrDefault()?.LocalTime;
        public DateTime? End => Events.LastOrDefault()?.LocalTime;
    }

    public sealed class EventResults
    {
        public List<WindowsEvent> Events { get; } = new List<WindowsEvent>();
        public List<string> ReadFailures { get; } = new List<string>();
        public bool Limited { get; set; }
    }

    public sealed class EventLogService
    {
        // AI 도움: Windows 이벤트 로그의 기간·수준 필터와 비정상 종료 후보 묶음을 구현했다.
        public EventResults Read(DateTime from, DateTime to, bool shutdownOnly, string channel, int? level, int limit = 300)
        {
            if (from > to || limit < 1 || limit > 500)
                throw new ArgumentOutOfRangeException(nameof(from), "조회 기간 또는 결과 범위를 확인하세요.");
            string fromUtc = from.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
            string toUtc = to.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
            string eventFilter = shutdownOnly
                ? "((EventID=41 and Provider[@Name='Microsoft-Windows-Kernel-Power']) or " +
                    "(EventID=6008 and Provider[@Name='EventLog']) or " +
                    "(EventID=1001 and (Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] or Provider[@Name='BugCheck'])))"
                : level.HasValue ? "Level=" + level.Value.ToString(CultureInfo.InvariantCulture) : "(Level=1 or Level=2 or Level=3)";
            string filter = "*[System[" + eventFilter + " and TimeCreated[@SystemTime >= '" + fromUtc +
                "' and @SystemTime <= '" + toUtc + "']]]";

            var result = new EventResults();
            if (shutdownOnly || channel != "Application")
                ReadChannel("System", filter, limit, result);
            if (!shutdownOnly && channel != "System")
                ReadChannel("Application", filter, limit, result);
            var sorted = result.Events.OrderByDescending(e => e.LocalTime).ThenByDescending(e => e.RecordId).ToList();
            result.Limited |= sorted.Count > limit;
            result.Events.Clear();
            result.Events.AddRange(sorted.Take(limit));
            return result;
        }

        private static void ReadChannel(string channel, string filter, int limit, EventResults result)
        {
            try
            {
                var query = new EventLogQuery(channel, PathType.LogName, filter) { ReverseDirection = true };
                using (var reader = new EventLogReader(query))
                {
                    for (int i = 0; i <= limit; i++)
                    {
                        using (EventRecord record = reader.ReadEvent(TimeSpan.FromSeconds(4)))
                        {
                            if (record == null)
                                return;
                            if (i == limit)
                            {
                                result.Limited = true;
                                return;
                            }
                            result.Events.Add(new WindowsEvent
                            {
                                LocalTime = record.TimeCreated,
                                Provider = record.ProviderName,
                                Channel = channel,
                                Id = record.Id,
                                Level = record.Level,
                                RecordId = record.RecordId,
                                Message = Description(record)
                            });
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is EventLogException || ex is UnauthorizedAccessException || ex is SecurityException)
            {
                result.ReadFailures.Add(channel + " 로그 조회 불가 (" + ex.GetType().Name + ")");
            }
        }

        private static string Description(EventRecord record)
        {
            try
            {
                string message = record.FormatDescription();
                if (!string.IsNullOrWhiteSpace(message))
                    return message;
            }
            catch (EventLogException) { }

            try
            {
                string data = string.Join(" / ", record.Properties.Select(p => Convert.ToString(p.Value))
                    .Where(value => !string.IsNullOrWhiteSpace(value)).Take(12));
                if (!string.IsNullOrWhiteSpace(data))
                    return "설명 리소스 조회 불가. 이벤트 데이터 " + data;
            }
            catch (EventLogException) { }
            return "이벤트 설명 조회 불가";
        }

        /// <summary>Groups nearby restart records as candidates. A group does not establish a distinct incident.</summary>
        public static List<ShutdownGroup> GroupShutdown(IEnumerable<WindowsEvent> events)
        {
            var groups = new List<ShutdownGroup>();
            ShutdownGroup current = null;
            foreach (WindowsEvent row in events.Where(e => ShutdownKind(e) != 0).OrderBy(e => e.LocalTime).ThenBy(e => e.RecordId))
            {
                if (current == null || !row.LocalTime.HasValue || !current.Start.HasValue ||
                    row.LocalTime.Value - current.Start.Value > TimeSpan.FromMinutes(5) ||
                    current.Events.Any(e => ShutdownKind(e) == ShutdownKind(row)))
                {
                    current = new ShutdownGroup();
                    groups.Add(current);
                }
                current.Events.Add(row);
            }
            groups.Reverse();
            return groups;
        }

        private static int ShutdownKind(WindowsEvent row)
        {
            if (!Is(row.Channel, "System"))
                return 0;
            if (row.Id == 41 && Is(row.Provider, "Microsoft-Windows-Kernel-Power"))
                return 41;
            if (row.Id == 6008 && Is(row.Provider, "EventLog"))
                return 6008;
            if (row.Id == 1001 && (Is(row.Provider, "Microsoft-Windows-WER-SystemErrorReporting") || Is(row.Provider, "BugCheck")))
                return 1001;
            return 0;
        }

        public static string Explain(WindowsEvent row)
        {
            switch (ShutdownKind(row))
            {
                case 41: return "정상 종료 절차 없이 다시 시작한 기록입니다. 시간대가 가까운 BugCheck, 전원 및 장치 로그를 확인하세요.";
                case 6008: return "Windows가 이전 종료를 비정상 종료로 기록했습니다. 상세 설명에 이전 종료 시각이 있을 수 있습니다.";
                case 1001: return "중지 오류 후 다시 시작한 기록입니다. 메시지에 있는 오류 코드와 덤프 정보를 확인하세요.";
            }
            if (Is(row.Channel, "Application") && row.Id == 1000 && Is(row.Provider, "Application Error"))
                return "응용 프로그램 오류입니다. 메시지에서 문제 프로그램, 오류 모듈과 예외 코드를 확인하세요.";
            if (Is(row.Channel, "Application") && row.Id == 1002 && Is(row.Provider, "Application Hang"))
                return "응답 중지 기록입니다. 발생 시간, 프로그램과 주변 이벤트를 함께 확인하세요.";
            if (Is(row.Channel, "System") && Is(row.Provider, "Microsoft-Windows-WHEA-Logger") &&
                (row.Id == 17 || row.Id == 18 || row.Id == 19))
                return "Windows가 하드웨어 오류를 보고했습니다. 메시지의 오류 원본과 구성 요소를 확인하세요.";
            if (Is(row.Channel, "System") && Is(row.Provider, "disk") && (row.Id == 7 || row.Id == 51 || row.Id == 153))
                return "디스크 읽기·쓰기 경로의 오류 또는 재시도 기록입니다. 메시지의 디스크와 주변 기록을 확인하세요.";
            return "공급자와 메시지를 확인하고 같은 시간대의 관련 이벤트를 살펴보세요.";
        }

        private static bool Is(string actual, string expected) =>
            string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
    }
}
