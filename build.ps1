param([switch]$Bake,[switch]$Check)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$opts=@('/nologo','/codepage:65001','/utf8output','/optimize+','/platform:x64','/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
New-Item -ItemType Directory -Path work,work/bin -Force| Out-Null
if ($Bake -or !(Test-Path -LiteralPath 'work/art.bin')){
    New-Item -ItemType Directory -Path work/plates -Force | Out-Null
    $deps=@('/target:exe','/r:System.Xaml.dll','/out:work/baker.exe','/nowarn:0649')
    foreach($name in 'WindowsBase','PresentationCore','PresentationFramework'){$deps+="/r:$fx\WPF\$name.dll"}
    Get-ChildItem -LiteralPath art -Filter '*.png' | ForEach-Object {$deps+="/resource:$($_.FullName),atlas.$($_.Name)"}
    & "$fx\csc.exe" @opts @deps 'bake\*.cs'
    if($LASTEXITCODE){throw 'Art compiler failed'}
    & .\work\baker.exe
    if($LASTEXITCODE){throw 'Art baking failed'}
    if($Bake){return}
}
$deps=@('/unsafe','/resource:work/art.bin,dragon','/win32icon:art/ayan.ico','/win32manifest:app.manifest')
if ($Check){$deps+=@('/target:exe','/define:TEST','/out:work/bin/check.exe','tests\*.cs','/main:Ayan.Tests')}
else{$deps+=@('/target:winexe','/out:work/bin/阿砚随行.exe','/main:Ayan.Program')}
& "$fx\csc.exe" @opts @deps 'src\*.cs'
if($LASTEXITCODE){throw 'Application build failed'}
if (!$Check) {
    Copy-Item -LiteralPath 'LICENSE','art/LobeIcons-LICENSE.txt' -Destination 'work/bin' -Force
}