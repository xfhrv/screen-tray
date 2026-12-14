param(
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$stage = Join-Path $root 'dist\ScreenTray'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

$files = @(
    @{ Source = 'ScreenTray.exe'; Destination = 'ScreenTray.exe' },
    @{ Source = 'ScreenTray.exe.config'; Destination = 'ScreenTray.exe.config' },
    @{ Source = 'app.ico'; Destination = 'app.ico' },
    @{ Source = 'README.md'; Destination = 'README.md' },
    @{ Source = 'LICENSE'; Destination = 'LICENSE' },
    @{ Source = 'CHANGELOG.md'; Destination = 'CHANGELOG.md' }
)
foreach ($file in $files) {
    Copy-Item -LiteralPath (Join-Path $root $file.Source) -Destination (Join-Path $stage $file.Destination)
}
Copy-Item -LiteralPath (Join-Path $root 'assets') -Destination $stage -Recurse

$zipName = "ScreenTray-v$Version-windows.zip"
$zipPath = Join-Path $root $zipName
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipPath -CompressionLevel Optimal

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $entries = @($archive.Entries | ForEach-Object { $_.FullName })
} finally {
    $archive.Dispose()
}
if ($entries -notcontains 'ScreenTray.exe') { throw 'Package is missing ScreenTray.exe.' }
if ($entries -notcontains 'ScreenTray.exe.config') { throw 'Package is missing ScreenTray.exe.config.' }

$hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLower()
$item = Get-Item -LiteralPath $zipPath
Write-Host ''
Write-Host ("Package OK: {0}" -f $item.FullName) -ForegroundColor Green
Write-Host ("Entries:   {0}" -f $entries.Count)
Write-Host ("Size:      {0:N0} bytes" -f $item.Length)
Write-Host ("SHA-256:   {0}" -f $hash)
