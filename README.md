# PC CARE v1.0

PC CARE는 Windows 11 x64용 PC 진단 및 장애 관리 프로그램입니다. C# 7.3, .NET Framework 4.8, Windows Forms로 작성했습니다.

| 메뉴 | 기능 |
|---|---|
| 대시보드 | CPU·RAM 최근 60초 그래프, CPU·GPU 온도, 저장 공간 합산, 최근 24시간 이벤트 요약 |
| 하드웨어 | CPU, GPU와 전용 메모리, RAM 모듈, 메인보드, 디스크, 운영체제 |
| 프로세스 | 프로세스 찾기·정렬, 실행 경로, Working Set과 RAM 비율 |
| 저장장치 | 고정 드라이브 용량, 물리 디스크 연결 관계, 저장장치 상태와 대용량 파일 탐색 |
| 네트워크 | 어댑터 유형과 연결, IPv4·IPv6, 링크 속도, 송수신량 |
| 시스템 진단 | 기간·유형별 이벤트 검색, 규칙 안내, 비정상 종료 관련 기록 |
| 장애 이력 | SQL Server 장애 등록·검색·수정·삭제와 관련 이벤트 기록 |

## 1.0.3 장애 이력 개선

장애 이력의 표와 버튼을 다른 화면과 같은 스타일로 맞췄습니다. 해결 일시는 해결 상태에서만 입력하며, 같은 기록을 다른 창에서 먼저 저장한 경우 두 번째 저장을 막고 다시 검색하도록 안내합니다. [설치 파일과 검증 내역](https://github.com/matt1592/PC-CARE-/releases/tag/v1.0.3)을 확인할 수 있습니다.

## 실행

설치 파일 `PCCare_Setup_x64_1.0.3.msi`는 전체 사용자 설치입니다. 실행하면 관리자 권한(UAC)을 요청하고 `C:\Program Files\PC CARE`에 설치합니다. 1.0.2 이하 설치본은 먼저 제거합니다. 설치 파일의 소스와 빌드 방법은 [installer/README.md](installer/README.md)에 있습니다.

설치 없이 실행하려면 배포 폴더의 `PCCare.exe`를 실행합니다. 같은 폴더에 DLL과 `PCCare.exe.config`가 필요합니다. Windows 11의 .NET Framework 4.8 이상 런타임에서 실행합니다.

소스 빌드는 Visual Studio 2022의 **.NET 데스크톱 개발** 워크로드와 **.NET Framework 4.8 타게팅 팩**을 사용합니다. `PCCare.sln`을 열고 NuGet 패키지를 복원한 뒤 Release로 빌드합니다. 명령줄에서는 Visual Studio Developer PowerShell에서 `msbuild PCCare.sln /restore /p:Configuration=Release`를 실행합니다.

## CPU 온도 권한

CPU 센서가 관리자 권한을 요구하는 PC에서는 일반 실행 후 대시보드의 **CPU 온도 켜기**를 누르고 Windows 승인 창을 확인합니다. 승인하면 CPU 온도만 읽는 동반 프로세스가 시작됩니다. 온도 측정은 화면을 전환해도 계속되며 PC CARE 창을 닫으면 종료됩니다. 다음 실행에서 온도를 켤 때 새 승인을 받습니다.

## 장애 이력 설정

SQL Server Express(SQLEXPRESS)를 먼저 설치하고 실행해 둡니다. SQL Server는 설치 파일에 포함돼 있지 않습니다.

설치 파일로 설치하면 설치 중에 `Database\Install-PCCareDatabase.ps1`이 `01`, `02`를 실행해 `PCCare` 데이터베이스와 `dbo.Issues` 테이블을 자동으로 만듭니다. 설치를 실행한 Windows 계정으로 접속하므로 해당 계정에 데이터베이스 생성 권한이 필요합니다. 생성에 실패해도 설치는 완료되므로 `%ProgramData%\PC CARE\db-setup.log`를 확인합니다. SQL Server를 나중에 설치했거나 생성에 실패한 경우 관리자 권한 PowerShell에서 다시 실행합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "C:\Program Files\PC CARE\Database\Install-PCCareDatabase.ps1"
```

`03_seed_data.sql`은 가상 예시이며 자동 설치에 포함되지 않는 선택 사항입니다. 설치 파일 없이 소스에서 개발할 때는 SQLCMD로 직접 초기화할 수 있습니다.

```powershell
sqlcmd -S 'lpc:.\SQLEXPRESS' -E -C -b -f 65001 -i database/01_create_database.sql
sqlcmd -S 'lpc:.\SQLEXPRESS' -E -C -b -f 65001 -i database/02_create_tables.sql
sqlcmd -S 'lpc:.\SQLEXPRESS' -E -C -b -f 65001 -i database/03_seed_data.sql
```

배포본은 `PCCare.exe.config`, 소스는 `src/PCCare/App.config`에서 `PCCare` 연결 문자열을 설정합니다. 기본 인스턴스는 같은 PC의 `lpc:.\SQLEXPRESS`이고 Windows 통합 인증을 사용합니다. 서버 환경에 맞게 인스턴스 이름과 인증서를 구성합니다. 데이터베이스를 사용할 수 없는 경우에도 다른 메뉴를 사용할 수 있습니다.

센서와 SMART 제공 범위는 장치·드라이버·권한에 따라 달라집니다. 자세한 제한과 테스트 상태는 [알려진 제한](docs/KNOWN_ISSUES.md)를 참고합니다.

## 소스 이용과 외부 구성 요소

PC CARE 자체 작성 부분에 공개 라이선스를 부여하지 않았습니다. 해당 부분에 성립하는 권리는 각 권리자에게 유보됩니다. 외부 패키지와 포함 구성 요소에는 각 원 라이선스가 적용됩니다. [외부 구성 요소 고지](THIRD_PARTY_NOTICES.md)를 참고합니다.
