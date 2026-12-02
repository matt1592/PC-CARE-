# PC CARE 설치 프로그램 (v1.0.3)

설치 중 **관리자 권한(UAC)을 요청**하고, **장애 이력용 SQL Server 데이터베이스(`PCCare`)를 자동으로 만드는** WiX 5 설치 프로그램 소스입니다.

## 이전 버전(1.0.2)과 달라진 점

| 항목 | 1.0.2 | 1.0.3 |
|---|---|---|
| 설치 범위 | 사용자 단위 (`%LOCALAPPDATA%\PC CARE`) | 전체 사용자 (`C:\Program Files\PC CARE`), UAC 요청 |
| DB 생성 | 사용자가 SQLCMD로 `01`, `02` 수동 실행 | 설치 중 자동 생성 |
| .NET 4.8 확인 | WiX NetFx 확장 | 레지스트리 `Release >= 528040` 조건 |
| 시작 메뉴 | 사용자 | 모든 사용자 |

기존 1.0.2가 설치된 PC에서는 먼저 제거한 뒤 설치합니다. 전체 사용자로 설치된 이전 1.0.3 빌드는 새 빌드가 교체하도록 `AllowSameVersionUpgrades="yes"`를 설정했습니다.

## DB 생성 동작

`database/Install-PCCareDatabase.ps1`을 설치가 `Database\` 폴더로 복사하고, 파일 복사 직후 설치를 실행한 Windows 계정으로 실행합니다(`Impersonate="yes"`).

- `PCCare.exe.config`의 연결 문자열에서 SQL Server 인스턴스를 읽어 `master`로 접속하고 `01`, `02`를 순서대로 실행합니다(sqlcmd 불필요, .NET SqlClient 사용).
- 이미 DB/테이블이 있으면 아무것도 바꾸지 않습니다. `03` 예시 데이터는 넣지 않습니다.
- SQL Server가 없거나 실패해도 설치는 실패하지 않고 `%ProgramData%\PC CARE\db-setup.log`에 기록합니다. SQL Server Express를 설치한 뒤 스크립트를 관리자 권한 PowerShell에서 다시 실행하면 됩니다.
- 설치한 Windows 계정(SQL Server 관리자)을 기준으로 DB가 만들어지므로, 다른 Windows 계정에서는 장애 이력이 연결되지 않을 수 있습니다. SQL Server Express 자체는 설치하지 않습니다.
- 스크립트는 한글이 있어 **UTF-8(BOM 포함)**으로 저장해야 Windows PowerShell 5.1에서 깨지지 않습니다.

## payload 준비

설치되는 파일은 `installer/payload/` 폴더에 모읍니다(바이너리라 Git에는 올리지 않음). 구성은 다음과 같습니다.

```text
payload/
  PCCare.exe, PCCare.exe.config, *.dll      <- PCCare.sln Release 빌드 결과
  THIRD_PARTY_NOTICES.md                    <- 저장소 루트
  licenses/                                 <- 저장소의 licenses/ 전체
  Database/
    01_create_database.sql, 02_create_tables.sql, 03_seed_data.sql   <- 저장소의 database/
    Install-PCCareDatabase.ps1                                       <- 저장소의 database/
```

## 빌드

```powershell
cd installer
.\build.ps1
```

WiX 5.0.2(`.config/dotnet-tools.json`)와 .NET SDK가 필요합니다. 결과는 `installer/out/PCCare_Setup_x64_1.0.3.msi`입니다.
앱 버전을 올리면 `PCCare.wxs`의 `Version`과 `build.ps1`의 파일 이름도 함께 바꿉니다.

## 검증 결과 (2026-12-02)

- 설치 후 `db-setup.log`에 DB 생성 성공이 기록되고, 앱의 장애 이력 탭이 "검색 결과 0건"(연결 성공)으로 표시됨.
- 스크립트를 두 번 실행해도 오류·중복 없음(재실행 안전), SQL Server가 없을 때 약 16초 후 정상 종료.
