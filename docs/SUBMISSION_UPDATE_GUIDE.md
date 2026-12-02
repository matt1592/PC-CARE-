# 제출 문서/소스 수정 지침 (다른 PC의 작업자용)

`docs/INSPECTION_REPORT.md`, `installer/`, `database/Install-PCCareDatabase.ps1`을 먼저 읽고 아래를 제출 폴더(Release / Source / Documents)에 반영한다.
제출 파일 변경과 GitHub 푸시는 사용자가 내용을 확인한 뒤에 한다.

## 반영할 사항

1. **Release 폴더**
   - 새 설치 파일 `PCCare_Setup_x64_1.0.3.msi`를 넣는다. 이 파일은 저장소에 없다(바이너리). 사용자에게 받거나 `installer/README.md` 절차로 직접 빌드한다.
   - 설치 방식 설명을 바꾼다: 사용자 폴더 설치 → 전체 사용자 설치(`C:\Program Files\PC CARE`), 설치 시 관리자 권한(UAC) 요청.
2. **README.md / Readme-KO.md**의 "장애 이력 설정"
   - "SQL Server Express에서 `01`, `02`를 순서대로 실행"과 sqlcmd 명령 부분을 고친다.
     → 설치 프로그램이 `01`, `02`를 자동 실행한다. SQL Server Express는 먼저 설치되어 있어야 하며, 없으면 설치 후 `Database\Install-PCCareDatabase.ps1`을 관리자 권한 PowerShell에서 다시 실행한다.
   - `03`(예시 3건)은 자동 설치에 포함하지 않는 선택 사항이라고 적는다. 수동 sqlcmd 방법은 개발자용으로 남겨도 된다.
3. **Source 폴더**
   - `installer/`(PCCare.wxs, build.ps1, .config)와 `database/Install-PCCareDatabase.ps1`을 포함한다.
4. **Documents/프로젝트 설명서.pdf**
   - 설치 절차와 DB 초기화 절차를 위 내용에 맞게 갱신한다.
   - 점검 결과(`docs/INSPECTION_REPORT.md`)를 "검증/테스트" 항목에 반영한다.
   - 미해결 사항(점검 보고서 3장의 2~4번, 노트북 전용 기능 부재)을 "한계 및 향후 개선"에 적는다.
5. **docs/KNOWN_ISSUES.md**에 점검에서 확인한 제한을 추가할지 사용자에게 묻는다(예: 다른 Windows 계정에서는 장애 이력 미연결).
6. **THIRD_PARTY_NOTICES.md / licenses**는 바뀐 것이 없다.

## 앱 코드 수정 (`src/PCCare`)

- 네트워크 탭: 인터페이스 종류 53(Tailscale 등 프록시 가상)을 이름으로 표시.
- 하드웨어 탭: RAM 모듈 위치는 `DeviceLocator`로 구분하고, 제조사 코드(JEDEC)를 이름으로 변환. 가상 디스플레이 어댑터는 구분 표시하거나 제외.
- 노트북 대응: 배터리 잔량/충전 상태/전원 모드 표시 추가(`Win32_Battery`, `SystemInformation.PowerStatus`). 저장장치 탭의 SMART/온도 표시 여부 확인.
- 코드를 바꾸면 앱 버전을 올리고 `installer/PCCare.wxs`의 `Version`도 함께 올린 뒤 MSI를 다시 만든다.

## 확인할 때 주의

- 설치 테스트는 기존 PC CARE를 제거한 뒤 진행한다.
- 설치 후 `%ProgramData%\PC CARE\db-setup.log`에 "PCCare 데이터베이스와 dbo.Issues 테이블이 준비되었습니다."가 있는지 확인하고, 앱의 장애 이력 탭이 "검색 결과 0건"으로 보이는지 본다.
