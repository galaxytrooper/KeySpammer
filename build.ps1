[CmdletBinding()]
param(
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$version = '1.1.2'

$cscCandidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw '.NET Framework 4.x compiler (csc.exe) was not found. This build requires Windows with .NET Framework 4.8.'
}

$icon = Join-Path $root 'assets\keyspammer.ico'
$manifest = Join-Path $root 'assets\app.manifest'
if (-not (Test-Path $icon)) { throw 'Missing assets\keyspammer.ico. Run: python tools\make_icon.py' }
if (-not (Test-Path $manifest)) { throw 'Missing assets\app.manifest.' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$out = Join-Path $dist 'KeySpammer.exe'

$sourceFiles = @(
    'src\Native.cs',
    'src\Tapper.cs',
    'src\KeyCatalog.cs',
    'src\HotkeyService.cs',
    'src\Theme.cs',
    'src\Controls.cs',
    'src\MainForm.cs',
    'src\Program.cs',
    'src\AssemblyInfo.cs'
)
$sources = $sourceFiles | ForEach-Object { Join-Path $root $_ }
$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll') | ForEach-Object { '/reference:' + $_ }
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    ('/win32icon:' + $icon),
    ('/win32manifest:' + $manifest),
    ('/out:' + $out)
) + $refs + $sources

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$readme = Join-Path $root 'README.txt'
if (Test-Path $readme) {
    Copy-Item $readme (Join-Path $dist 'README.txt') -Force
}

$item = Get-Item $out
Write-Host ("Built {0} ({1:N0} bytes)" -f $item.FullName, $item.Length)

Get-ChildItem -Path $dist -Filter 'KeySpammer-*.zip' -File -ErrorAction SilentlyContinue | Remove-Item -Force
$zip = Join-Path $dist ("KeySpammer-$version.zip")
$zipItems = @($out)
if (Test-Path (Join-Path $dist 'README.txt')) {
    $zipItems += (Join-Path $dist 'README.txt')
}
if (Test-Path $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path $zipItems -DestinationPath $zip -CompressionLevel Optimal
Write-Host ("Packaged {0} ({1:N0} bytes)" -f $zip, (Get-Item $zip).Length)

if ($Test) {
    & (Join-Path $root 'test.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw 'Tests failed.'
    }
}
