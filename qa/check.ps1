[CmdletBinding()]
param([switch]$Smoke)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'

Push-Location -LiteralPath $root
try {
    & .\build.ps1 -Check
    & $compiler /nologo /utf8output /codepage:65001 /out:work/flight-tests.exe /r:System.Drawing.dll 'src\Flight.cs' 'qa\FlightChecks.cs'
    if ($LASTEXITCODE) { throw 'Flight test build failed' }
    & .\work\flight-tests.exe
    if ($LASTEXITCODE) { throw 'Flight tests failed' }

    & .\qa\run.ps1 -Exe work/bin/check.exe -Arg window -Timeout 30
    if ($LASTEXITCODE) { throw 'Window tests failed. See work/window.txt.' }
    Get-Content -LiteralPath work/window.txt -Encoding UTF8

    if ($Smoke) {
        $handle = $null
        if ([System.Threading.EventWaitHandle]::TryOpenExisting('Local\Ayan.MouseCompanion.Public.v1',[ref]$handle)) {
            $handle.Dispose()
            throw '请先退出正在运行的公开版阿砚随行，再测试程序启动。'
        }
        & .\build.ps1
        & $compiler /nologo /utf8output /codepage:65001 /out:work/smoke.exe 'qa\Smoke.cs'
        if ($LASTEXITCODE) { throw 'Smoke test build failed' }
        & .\qa\run.ps1 -Exe work/smoke.exe -Arg smoke -Timeout 30
        if ($LASTEXITCODE) { throw 'Smoke tests failed. See work/release.txt.' }
        Get-Content -LiteralPath work/release.txt -Encoding UTF8
    }
} finally {
    Pop-Location
}
