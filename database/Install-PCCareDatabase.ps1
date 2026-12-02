# PC CARE 장애 이력 DB 초기화 (설치 프로그램이 관리자 권한으로 호출합니다)
# - PCCare.exe.config 의 연결 문자열에서 SQL Server 인스턴스를 읽고, master 로 접속해 01, 02 스크립트를 순서대로 실행합니다.
# - 이미 DB/테이블이 있으면 아무것도 바꾸지 않습니다(스크립트가 IF NOT EXISTS 로 작성됨). 03 예시 데이터는 넣지 않습니다.
# - 어떤 경우에도 설치를 실패시키지 않도록 항상 종료 코드 0 으로 끝나며, 결과는 로그 파일에 남깁니다.
param(
    [string]$ConfigPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'PCCare.exe.config'),
    [string]$ScriptDir  = $PSScriptRoot,
    [string]$LogPath    = (Join-Path $env:ProgramData 'PC CARE\db-setup.log')
)

$ErrorActionPreference = 'Stop'
$logDir = Split-Path $LogPath -Parent
try { New-Item -ItemType Directory -Force $logDir | Out-Null } catch { }

function Write-Log([string]$msg) {
    $line = '{0:yyyy-MM-dd HH:mm:ss}  {1}' -f (Get-Date), $msg
    try { Add-Content -LiteralPath $LogPath -Value $line -Encoding UTF8 } catch { }
}

function Invoke-SqlFile($conn, [string]$path) {
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    # sqlcmd 의 GO 구분자 처리
    $batches = [regex]::Split($text, '(?im)^\s*GO\s*(?:--.*)?$') | Where-Object { $_.Trim().Length -gt 0 }
    foreach ($batch in $batches) {
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = $batch
        $cmd.CommandTimeout = 60
        [void]$cmd.ExecuteNonQuery()
    }
    Write-Log ('실행 완료: ' + (Split-Path $path -Leaf) + " ($($batches.Count) 배치)")
}

try {
    Write-Log ('=== DB 설정 시작 (사용자: {0}\{1}) ===' -f $env:USERDOMAIN, $env:USERNAME)
    Add-Type -AssemblyName System.Data

    # 1) 연결 문자열 읽기: 인스턴스가 바뀌었으면 PCCare.exe.config 를 따라간다
    $connStr = 'Data Source=lpc:.\SQLEXPRESS;Integrated Security=True;Connect Timeout=15;Application Name=PC CARE Setup'
    $dbName = 'PCCare'
    if (Test-Path -LiteralPath $ConfigPath) {
        $xml = New-Object Xml.XmlDocument
        $xml.Load($ConfigPath)
        $node = $xml.SelectSingleNode("//connectionStrings/add[@name='PCCare']")
        if ($node) {
            # (PowerShell 5.1 에서 SqlConnectionStringBuilder 속성 접근이 불안정해 정규식으로 처리)
            $cs = [string]$node.connectionString
            $catalogPattern = '(?i)(?:^|;)\s*(?:Initial Catalog|Database)\s*=\s*([^;]+)'
            $m = [regex]::Match($cs, $catalogPattern)
            if ($m.Success) { $dbName = $m.Groups[1].Value.Trim() }
            $cs = [regex]::Replace($cs, $catalogPattern, '')
            $cs = [regex]::Replace($cs, '(?i)(?:^|;)\s*Connect Timeout\s*=\s*[^;]*', '')
            $connStr = $cs.Trim(';') + ';Initial Catalog=master;Connect Timeout=15'
        }
    }
    if ($dbName -ne 'PCCare') { Write-Log "경고: 설정의 DB 이름($dbName)이 SQL 스크립트의 PCCare 와 다릅니다. 설정을 확인하세요." }

    # 2) 접속 (SQL Server 미설치/중지 시 여기서 끝낸다)
    $conn = New-Object Data.SqlClient.SqlConnection($connStr)
    try { $conn.Open() }
    catch {
        Write-Log ('SQL Server에 연결하지 못했습니다. SQL Server Express(SQLEXPRESS)를 설치/시작한 뒤 이 스크립트를 다시 실행하세요: ' + $_.Exception.Message)
        exit 0
    }

    try {
        Write-Log ('연결됨: ' + $conn.DataSource + ' / ' + $conn.ServerVersion)
        Invoke-SqlFile $conn (Join-Path $ScriptDir '01_create_database.sql')
        Invoke-SqlFile $conn (Join-Path $ScriptDir '02_create_tables.sql')

        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "SELECT OBJECT_ID(N'[$dbName].dbo.Issues', N'U')"
        $ok = $cmd.ExecuteScalar()
        if ($ok -is [DBNull] -or $null -eq $ok) { Write-Log '실패: dbo.Issues 테이블을 확인하지 못했습니다.' }
        else { Write-Log 'PCCare 데이터베이스와 dbo.Issues 테이블이 준비되었습니다.' }
    }
    finally { $conn.Dispose() }
}
catch {
    Write-Log ('DB 설정 실패: ' + $_.Exception.Message)
}
exit 0
