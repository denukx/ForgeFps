param(
    [string]$DataDir = (Join-Path $env:TEMP 'FPSForge-selftest-run')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) not found.' }
$dll = Join-Path $env:TEMP 'FPSForge.SelfTestHost.dll'
$files = Get-ChildItem -Path $src -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
$argsList = @(
    '/nologo', '/target:library', '/optimize+', '/codepage:65001', '/platform:anycpu',
    "/out:$dll",
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll', '/reference:System.Web.Extensions.dll', '/reference:System.Management.dll'
) + $files
& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Selftest host build failed ($LASTEXITCODE)" }

if (Test-Path $DataDir) { Remove-Item -Recurse -Force $DataDir }
$env:FPSFORGE_DATA_DIR = $DataDir
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
$type = $asm.GetType('FPSForge.Program')
$method = $type.GetMethod('RunSelfTest', [Reflection.BindingFlags]'NonPublic,Static')
$method.Invoke($null, @())
$report = Join-Path $DataDir 'selftest.txt'
if (Test-Path $report) { Get-Content -LiteralPath $report -Raw -Encoding UTF8 } else { throw "No selftest report at $report" }
