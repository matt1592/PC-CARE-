$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location $PSScriptRoot

if (-not (Test-Path 'payload\PCCare.exe')) {
    throw 'payload 폴더가 비어 있습니다. installer/README.md 의 "payload 준비"를 먼저 진행하세요.'
}

dotnet tool restore
New-Item -ItemType Directory -Force out | Out-Null
dotnet tool run wix build PCCare.wxs -arch x64 -o out\PCCare_Setup_x64_1.0.3.msi
Write-Host '완료: installer\out\PCCare_Setup_x64_1.0.3.msi'
