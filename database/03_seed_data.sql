USE [PCCare];
GO

-- All rows below are fictional examples. Existing records remain untouched.
INSERT INTO dbo.Issues (Title, Category, OccurredAt, Symptoms, RelatedEvent, SuspectedCause,
                        Resolution, Status, ResolvedAt)
SELECT Seed.Title, Seed.Category, Seed.OccurredAt, Seed.Symptoms, Seed.RelatedEvent,
       Seed.SuspectedCause, Seed.Resolution, Seed.Status, Seed.ResolvedAt
FROM (VALUES
    (N'[가상] 영상 편집 도구 응답 없음', N'응용 프로그램', CONVERT(datetime2(0), '2026-11-15T13:20:00'),
     N'대용량 프로젝트를 열고 난 뒤 창 응답이 멈췄다.', N'예시 Application Hang 1002',
     N'특정 확장 기능과 프로그램 버전 사이의 충돌 가능성', N'확장 기능을 끄고 재현 여부를 확인했다.',
     N'해결', CONVERT(datetime2(0), '2026-11-15T14:05:00')),
    (N'[가상] 유선 연결 일시 끊김', N'네트워크', CONVERT(datetime2(0), '2026-11-16T10:40:00'),
     N'유선 어댑터 연결 상태가 몇 초 동안 끊겼다.', N'', N'케이블 또는 포트 접촉 불량 가능성',
     N'', N'처리 중', NULL),
    (N'[가상] 파일 읽기 지연', N'저장장치', CONVERT(datetime2(0), '2026-11-17T09:30:00'),
     N'연습용 폴더를 열 때 읽기 작업이 지연됐다.', N'예시 Disk 153', N'', N'', N'접수', NULL)
) AS Seed (Title, Category, OccurredAt, Symptoms, RelatedEvent, SuspectedCause, Resolution, Status, ResolvedAt)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Issues AS Existing
    WHERE Existing.Title = Seed.Title AND Existing.OccurredAt = Seed.OccurredAt
);
GO
