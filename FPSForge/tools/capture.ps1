param(
    [string]$OutDir = 'C:\Users\denuk\FPSForge\shots',
    [switch]$KeepOpen,
    [string[]]$ExtraArgs = @()
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
if (-not ('Shot.Native' -as [type])) {
Add-Type -Namespace Shot -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
[DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
public struct RECT { public int Left, Top, Right, Bottom; }
'@
}
[void][Shot.Native]::SetProcessDPIAware()
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

Get-Process -Name FPSForge -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 500

$exe = 'C:\Users\denuk\FPSForge\bin\FPSForge.exe'
$argsList = @() + $ExtraArgs
$proc = Start-Process -FilePath $exe -ArgumentList $argsList -PassThru
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $proc.Refresh()
    if ($proc.HasExited) { break }
    if ($proc.MainWindowHandle -ne [IntPtr]::Zero) { break }
}
if ($proc.HasExited) { throw "FPSForge exited early (code $($proc.ExitCode))" }
$h = $proc.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { throw 'Main window not found' }
[void][Shot.Native]::ShowWindow($h, 9)
[void][Shot.Native]::SetForegroundWindow($h)
Start-Sleep -Milliseconds 1800

$rect = New-Object Shot.Native+RECT
[void][Shot.Native]::GetWindowRect($h, [ref]$rect)
$w = $rect.Right - $rect.Left
$hgt = $rect.Bottom - $rect.Top
Write-Host "window: $($rect.Left),$($rect.Top) ${w}x${hgt}"

$names = @('0-overview', '1-tweaks', '2-games', '3-system', '4-startup', '5-processes', '6-rollback')
for ($i = 0; $i -lt 7; $i++) {
    # click nav button i in sidebar: window-relative (112, 104 + i*50); adjust by borderless edge offset if window size differs from client size
    $edge = [Math]::Max(0, [int](($w - 1240) / 2))
    $edge = [Math]::Min($edge, 12)
    $x = $rect.Left + 112
    $y = $rect.Top + 104 + $i * 50
    [void][Shot.Native]::SetCursorPos($x, $y)
    Start-Sleep -Milliseconds 180
    [Shot.Native]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [Shot.Native]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 900
    $bmp = New-Object System.Drawing.Bitmap($w, $hgt)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
    $g.Dispose()
    $path = Join-Path $OutDir ($names[$i] + '.png')
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "saved $path"
    if ($i -lt 6) { [void][Shot.Native]::SetCursorPos($rect.Left + 700, $rect.Top + 500); Start-Sleep -Milliseconds 150 }
}
if (-not $KeepOpen) {
    try { $proc.CloseMainWindow() | Out-Null; Start-Sleep -Milliseconds 500 } catch { }
    if (-not $proc.HasExited) { try { $proc.Kill() } catch { } }
    Write-Host 'closed'
} else {
    Write-Host "kept open pid=$($proc.Id)"
}
