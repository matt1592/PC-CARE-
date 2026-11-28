# Windows 회귀 검증

Visual Studio 2022와 .NET Framework 4.8 Developer Pack이 설치된 Windows x64에서 솔루션을 Release로 빌드합니다. 저장소 루트에서 PowerShell로 검증을 실행합니다.

```powershell
.\tests\Invoke-RegressionChecks.ps1
.\tests\Invoke-RegressionChecks.ps1 -ForceDatabaseFailure
```

검증 도구는 Release 실행파일과 의존성을 임시 폴더에 복사합니다. `-ReleasePath`로 검증할 Release 폴더를 지정할 수 있습니다. 두 번째 명령은 복사본에서만 존재하지 않는 SQL Server 데이터베이스를 지정하고 실패 안내가 표시되는지 검사합니다. 실제 데이터베이스의 내용을 변경하지 않습니다.

- `FunctionalChecks.cs`는 CPU·RAM 표본, 실 하드웨어 항목, 프로세스, Windows 이벤트 필터, 네트워크 및 저장 공간을 확인합니다. 저장 공간에는 크기가 다른 가상 드라이브 두 개를 포함합니다.
- `WinFormsChecks.cs`는 실제 WinForms 창을 열어 7개 메뉴의 전환, 차트 갱신, 프로세스 검색·정렬, 장애 이력 연결 상태 및 정상 종료를 확인합니다. 실제 Windows DPI를 출력하고, 필요한 경우 컨트롤에서만 125% 배율을 재현합니다.

관리 정책에 따라 WMI나 이벤트 로그에 접근할 수 없으면 해당 검사는 `BLOCKED`로 표시합니다. SQL Server의 실제 CRUD, SSD SMART, 대용량 파일 탐색 및 최근 검증 결과는 [테스트 결과](../docs/TEST_REPORT.md)를 참고합니다.
