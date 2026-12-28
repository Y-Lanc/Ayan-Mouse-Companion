[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string] $Exe,
    [Parameter(Mandatory=$true)][string] $Arg,
    [ValidateRange(1,3600)][int] $Timeout = 30
)
$ErrorActionPreference = 'Stop'
if ($Arg -cnotmatch '\A[a-z]+\z') { throw '-Arg must be a single lowercase English word.' }
$project = Split-Path -Parent $PSScriptRoot
if (-not [IO.Path]::IsPathRooted($Exe)) { $Exe = Join-Path $project $Exe }
$target = Get-Item -LiteralPath $Exe -ErrorAction Stop
if ($target.PSIsContainer -or $target.Extension -ine '.exe') { throw '-Exe must name an executable file.' }
$source = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'Isolated.cs')
$work = Join-Path $project 'work'
if (-not (Test-Path -LiteralPath $work -PathType Container)) {
    New-Item -Path $work -ItemType Directory | Out-Null
}
$launcher = Join-Path $work 'isolated.exe'
if (-not (Test-Path -LiteralPath $launcher -PathType Leaf) -or
    (Get-Item -LiteralPath $launcher).LastWriteTimeUtc -lt $source.LastWriteTimeUtc) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $csc)) {
        $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    }
    & $csc /nologo /optimize+ /target:exe "/out:$launcher" $source.FullName
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
& $launcher $target.FullName $Arg $Timeout $project
exit $LASTEXITCODE
