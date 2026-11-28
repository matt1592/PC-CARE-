[CmdletBinding()]
param(
    [string] $ReleasePath = (Join-Path $PSScriptRoot '../src/PCCare/bin/Release'),

    [string] $RunPath = (Join-Path ([IO.Path]::GetTempPath()) "PCCareChecks_$([Guid]::NewGuid().ToString('N'))"),

    [switch] $SkipWinForms,

    [switch] $ForceDatabaseFailure
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($ForceDatabaseFailure -and $SkipWinForms) {
    throw 'The forced database failure is a Windows Forms check.'
}
$release = Get-Item -LiteralPath $ReleasePath
if (-not (Test-Path -LiteralPath (Join-Path $release.FullName 'PCCare.exe') -PathType Leaf)) {
    throw 'ReleasePath must contain PCCare.exe. Build the Release configuration first.'
}

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1
if (-not $compiler) { throw 'The Visual Studio .NET Framework C# compiler could not be located.' }
$framework = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8'
if (-not (Test-Path -LiteralPath $framework -PathType Container)) {
    throw 'The .NET Framework 4.8 Developer Pack is required.'
}

if (Test-Path -LiteralPath $RunPath) { throw 'RunPath must identify a new directory.' }
$run = New-Item -Path $RunPath -ItemType Directory
Get-ChildItem -LiteralPath $release.FullName -Force | Copy-Item -Destination $run.FullName -Recurse
$app = Join-Path $run.FullName 'PCCare.exe'
$appConfig = "$app.config"

function Invoke-CheckApp {
    param([string] $Name, [string[]] $References)

    $source = Join-Path $PSScriptRoot "$Name.cs"
    $output = Join-Path $run.FullName "$Name.exe"
    $compilerArgs = @('/nologo', '/target:exe', '/langversion:7.3', "/out:$output", "/reference:$app")
    foreach ($reference in $References) {
        $compilerArgs += "/reference:$(Join-Path $framework $reference)"
    }
    & $compiler @compilerArgs $source
    if ($LASTEXITCODE -ne 0) { throw "$Name did not compile." }
    Copy-Item -LiteralPath $appConfig -Destination "$output.config"
    & $output
    if ($LASTEXITCODE -ne 0) { throw "$Name exited $LASTEXITCODE." }
}

Write-Output "Verification work directory $($run.FullName)"
$originalExpectation = $env:PCCARE_EXPECT_DB_FAILURE
try {
    $env:PCCARE_EXPECT_DB_FAILURE = if ($ForceDatabaseFailure) { '1' } else { $null }
    if ($ForceDatabaseFailure) {
        $settings = [xml](Get-Content -LiteralPath $appConfig -Raw)
        $localDb = $settings.SelectSingleNode("/configuration/connectionStrings/add[@name='PCCare']")
        if (-not $localDb) { throw 'The PCCare connection string is missing.' }
        $absentDatabase = "PCCare_Missing_$([Guid]::NewGuid().ToString('N'))"
        $localDb.SetAttribute('connectionString',
            "Data Source=lpc:.\SQLEXPRESS;Initial Catalog=$absentDatabase;Integrated Security=True;Connect Timeout=2")
        $settings.Save($appConfig)
    }

    Invoke-CheckApp 'FunctionalChecks' @('System.Management.dll')
    if (-not $SkipWinForms) {
        Invoke-CheckApp 'WinFormsChecks' @('System.Drawing.dll','System.Windows.Forms.dll','System.Windows.Forms.DataVisualization.dll')
    }
}
finally {
    $env:PCCARE_EXPECT_DB_FAILURE = $originalExpectation
}
