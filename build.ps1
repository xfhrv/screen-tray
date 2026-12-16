param(
    [switch]$RecreateIcon
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Cannot find the .NET Framework compiler: $csc"
}

if ($RecreateIcon) {
    $iconGenExe = Join-Path $env:TEMP 'ScreenTrayIconGen.exe'
    & $csc /nologo /target:exe "/out:$iconGenExe" /r:System.Drawing.dll "$root\tools\IconGen.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Icon generator build failed.' }
    & $iconGenExe "$root\app.ico"
    if ($LASTEXITCODE -ne 0) { throw 'Icon generation failed.' }
}

$sources = @(
    "$root\Program.cs",
    "$root\TrayApplicationContext.cs",
    "$root\TrayFeatures.cs",
    "$root\TaskbarWatcher.cs",
    "$root\DisplayApi.cs",
    "$root\StartupManager.cs",
    "$root\AppLog.cs",
    "$root\AssemblyInfo.cs"
)

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/codepage:65001',
    '/optimize+',
    '/debug-',
    "/win32icon:$root\app.ico",
    "/win32manifest:$root\app.manifest",
    "/resource:$root\app.ico,ScreenTray.app.ico",
    '/r:System.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    "/out:$root\ScreenTray.exe"
) + $sources

& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { throw 'ScreenTray build failed.' }

$exe = Get-Item -LiteralPath "$root\ScreenTray.exe"
Write-Host ("Build OK: {0} ({1:N1} KB)" -f $exe.FullName, ($exe.Length / 1KB))
