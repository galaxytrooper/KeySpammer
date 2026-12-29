[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$cscCandidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $cscCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) {
    throw '.NET Framework 4.x compiler (csc.exe) was not found. This build requires Windows with .NET Framework 4.8.'
}

$buildDir = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
$out = Join-Path $buildDir 'KeySpammer.Tests.exe'

$sourceFiles = @(
    'src\Native.cs',
    'src\Tapper.cs',
    'src\KeyCatalog.cs',
    'tests\TestRunner.cs'
)
$sources = $sourceFiles | ForEach-Object { Join-Path $root $_ }
$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll') | ForEach-Object { '/reference:' + $_ }
$cscArgs = @(
    '/nologo',
    '/target:exe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    ('/out:' + $out)
) + $refs + $sources

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Test compilation failed with exit code $LASTEXITCODE"
}

Write-Host ''
& $out
$testExit = $LASTEXITCODE
Write-Host ''
if ($testExit -ne 0) {
    throw "Tests failed with exit code $testExit"
}

# UI integration tests: a hidden MainForm driven by a fake input backend. No real keys,
# real mouse movement, or foreground changes are involved.
$uiOut = Join-Path $buildDir 'KeySpammer.UiTests.exe'
$uiSourceFiles = @(
    'src\Native.cs',
    'src\Tapper.cs',
    'src\KeyCatalog.cs',
    'src\HotkeyService.cs',
    'src\Theme.cs',
    'src\Controls.cs',
    'src\MainForm.cs',
    'tests\UiTestRunner.cs'
)
$uiSources = $uiSourceFiles | ForEach-Object { Join-Path $root $_ }
$uiCscArgs = @(
    '/nologo',
    '/target:exe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    ('/out:' + $uiOut)
) + $refs + $uiSources

& $csc @uiCscArgs
if ($LASTEXITCODE -ne 0) {
    throw "UI test compilation failed with exit code $LASTEXITCODE"
}

Write-Host ''
& $uiOut
$uiTestExit = $LASTEXITCODE
Write-Host ''
if ($uiTestExit -ne 0) {
    throw "UI tests failed with exit code $uiTestExit"
}

Write-Host 'All automated checks passed.'
