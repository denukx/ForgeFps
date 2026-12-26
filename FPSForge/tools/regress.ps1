param(
    [string]$DataDir = (Join-Path $env:TEMP 'FPSForge-regression-data')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) not found.' }
$dll = Join-Path $env:TEMP 'FPSForge.Regression.dll'
$files = Get-ChildItem -Path $src -Filter '*.cs' | Where-Object { $_.Name -ne 'Program.cs' } | Sort-Object Name | ForEach-Object { $_.FullName }
$files += (Join-Path $PSScriptRoot 'regress.cs')
$argsList = @(
    '/nologo', '/target:library', '/optimize+', '/codepage:65001', '/platform:anycpu',
    "/out:$dll",
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll', '/reference:System.Web.Extensions.dll', '/reference:System.Management.dll'
) + $files
& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Test build failed ($LASTEXITCODE)" }

if (Test-Path $DataDir) { Remove-Item -Recurse -Force $DataDir }
$env:FPSFORGE_DATA_DIR = $DataDir
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
$report = [FPSForge.Regression]::Run()
Write-Output $report
if ($report -notmatch 'RESULT OK') { exit 1 }
Write-Output "Data dir: $DataDir"
