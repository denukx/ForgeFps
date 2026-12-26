param(
    [string]$OutDir = (Join-Path $env:TEMP 'FPSForge-uismoke'),
    [switch]$CopyLiveData,
    [switch]$SeedStartupBackup,
    [switch]$SeedSampleGame,
    [switch]$ScrollPages
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'src'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) not found.' }
$dll = Join-Path $env:TEMP 'FPSForge.UiSmoke.dll'
$files = Get-ChildItem -Path $src -Filter '*.cs' | Where-Object { $_.Name -ne 'Program.cs' } | Sort-Object Name | ForEach-Object { $_.FullName }
$argsList = @(
    '/nologo', '/target:library', '/optimize+', '/codepage:65001', '/platform:anycpu',
    "/out:$dll",
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll', '/reference:System.Web.Extensions.dll', '/reference:System.Management.dll'
) + $files
& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "UI smoke build failed ($LASTEXITCODE)" }

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$data = Join-Path $OutDir 'data'
if (Test-Path $data) { Remove-Item -Recurse -Force $data }
New-Item -ItemType Directory -Force -Path $data | Out-Null
if ($CopyLiveData) {
    $live = Join-Path $env:LOCALAPPDATA 'FPSForge'
    if (Test-Path $live) { Copy-Item (Join-Path $live '*') $data -Recurse -Force }
}
if ($SeedStartupBackup) {
    $bp = Join-Path $data 'backup.json'
    if (-not (Test-Path $bp)) {
        '{"Entries":[],"OriginalPowerPlanGuid":"","OriginalPowerPlanName":"","CreatedPowerPlanGuid":"","CreatedAt":""}' | Set-Content -LiteralPath $bp -Encoding UTF8
    }
    $j = Get-Content -LiteralPath $bp -Raw | ConvertFrom-Json
    $extra = [pscustomobject]@{
        Hive = 'HKCU'; Key = 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run'; Name = 'Discord';
        Kind = 'Binary'; Existed = $false; Value = ''; CapturedAt = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss'); TweakId = ''; Scope = 'startup'
    }
    $j.Entries = @($j.Entries) + $extra
    $j | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $bp -Encoding UTF8
}
if ($SeedSampleGame) {
    $gp = Join-Path $data 'games.json'
    $sample = @{ Games = @(@{ Name = 'Counter-Strike 2'; Path = 'C:\Games\Counter-Strike 2\cs2.exe'; Source = 'Steam'; AddedAt = '2026-12-23'; CpuMode = 'nosmt'; CpuMask = $null; LowerApps = @('firefox', 'Discord') }); RemovedPaths = @() }
    $sample | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $gp -Encoding UTF8
}
$env:FPSFORGE_DATA_DIR = $data
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))

[FPSForge.SystemInfo]::Load()
[FPSForge.SystemInfo]::GpuName = 'NVIDIA GeForce RTX 4060 Ti'
[FPSForge.SystemInfo]::GpuDriver = '32.0.16.2147'
[FPSForge.SystemInfo]::IsNvidia = $true
# Production exe requires UAC now; the in-process host is not elevated, so mirror the production state for screenshots.
[FPSForge.SystemInfo]::IsAdmin = $true

$form = New-Object FPSForge.MainForm
$form.StartPosition = [Windows.Forms.FormStartPosition]::Manual
$form.Location = New-Object Drawing.Point(-4000, -4000)
$form.ShowInTaskbar = $false
$exit = 0
try {
    $form.Show()
    [Windows.Forms.Application]::DoEvents()
    Start-Sleep -Milliseconds 500
    [Windows.Forms.Application]::DoEvents()
    for ($i = 0; $i -lt 7; $i++) {
        $form.ActivatePage($i)
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 350
        [Windows.Forms.Application]::DoEvents()
        $bmp = New-Object Drawing.Bitmap($form.Width, $form.Height)
        try {
            $form.DrawToBitmap($bmp, (New-Object Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
            $path = Join-Path $OutDir ("{0}.png" -f $i)
            $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
            Write-Output "saved $path $($bmp.Width)x$($bmp.Height)"
        } finally { $bmp.Dispose() }
    }
    if ($ScrollPages) {
        $form.ActivatePage(3)
        [Windows.Forms.Application]::DoEvents()
        $pagesField = [FPSForge.MainForm].GetField('_pages', [Reflection.BindingFlags]'Instance,NonPublic')
        $pages = $pagesField.GetValue($form)
        $sysPage = $pages[3]
        $scrollField = [FPSForge.PageBase].GetField('Scroll', [Reflection.BindingFlags]'Instance,NonPublic')
        $scroll = $scrollField.GetValue($sysPage)
        $scroll.ScrollBy(99999)
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 250
        [Windows.Forms.Application]::DoEvents()
        $bmp = New-Object Drawing.Bitmap($form.Width, $form.Height)
        try {
            $form.DrawToBitmap($bmp, (New-Object Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
            $path = Join-Path $OutDir '3b-shortcuts.png'
            $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
            Write-Output "saved $path"
        } finally { $bmp.Dispose() }

        $form.ActivatePage(4)
        [Windows.Forms.Application]::DoEvents()
        $stPage = $pages[4]
        $stScroll = $scrollField.GetValue($stPage)
        $stScroll.ScrollBy(99999)
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 250
        [Windows.Forms.Application]::DoEvents()
        $bmp = New-Object Drawing.Bitmap($form.Width, $form.Height)
        try {
            $form.DrawToBitmap($bmp, (New-Object Drawing.Rectangle(0, 0, $form.Width, $form.Height)))
            $path = Join-Path $OutDir '4b-uwp.png'
            $bmp.Save($path, [Drawing.Imaging.ImageFormat]::Png)
            Write-Output "saved $path"
        } finally { $bmp.Dispose() }
    }
} catch {
    $exit = 1
    Write-Output "UI SMOKE ERROR: $($_.Exception.ToString())"
} finally {
    try { $form.Close(); [Windows.Forms.Application]::DoEvents() } catch { }
    try { $form.Dispose() } catch { }
}
exit $exit
