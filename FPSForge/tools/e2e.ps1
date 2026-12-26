param(
    [string]$OutDir = 'C:\Users\denuk\FPSForge\shots'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
if (-not ('E2E.Native' -as [type])) {
Add-Type -Namespace E2E -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
[DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr pid);
[DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
[DllImport("user32.dll")] public static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);
[DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder sb, int max);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder sb, int max);
public struct RECT { public int Left, Top, Right, Bottom; }
'@
}
[void][E2E.Native]::SetProcessDPIAware()
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

function Get-Info([IntPtr]$h) {
    $cb = New-Object System.Text.StringBuilder 256
    $tb = New-Object System.Text.StringBuilder 256
    [void][E2E.Native]::GetClassName($h, $cb, 256)
    [void][E2E.Native]::GetWindowText($h, $tb, 256)
    return "hwnd=$h class=$($cb.ToString()) titleLen=$($tb.Length)"
}
function Click-Rel([int]$x, [int]$y, $rect) {
    [void][E2E.Native]::SetCursorPos($rect.Left + $x, $rect.Top + $y)
    Start-Sleep -Milliseconds 220
    [E2E.Native]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [E2E.Native]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
}
function Grab([string]$name, $rect) {
    $w = $rect.Right - $rect.Left; $h = $rect.Bottom - $rect.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
    $g.Dispose()
    $path = Join-Path $OutDir $name
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "saved $name"
}

Get-Process -Name FPSForge -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 400
# Isolated state: e2e never touches the user's working backups or log.
$st = Join-Path $env:TEMP 'FPSForge-e2e-state'
if (Test-Path $st) { Remove-Item -Recurse -Force $st }
$env:FPSFORGE_DATA_DIR = $st

$proc = Start-Process -FilePath 'C:\Users\denuk\FPSForge\bin\FPSForge.exe' -ArgumentList @('--page=1') -PassThru
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $proc.Refresh()
    if ($proc.HasExited -or $proc.MainWindowHandle -ne [IntPtr]::Zero) { break }
}
if ($proc.HasExited) { throw "FPSForge exited early ($($proc.ExitCode))" }
$h = $proc.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { throw 'No main window' }
[void][E2E.Native]::ShowWindow($h, 6)
Start-Sleep -Milliseconds 250
[void][E2E.Native]::ShowWindow($h, 9)
Start-Sleep -Milliseconds 200
$fg0 = [E2E.Native]::GetForegroundWindow()
$fgThread = [E2E.Native]::GetWindowThreadProcessId($fg0, [IntPtr]::Zero)
$curThread = [E2E.Native]::GetCurrentThreadId()
[void][E2E.Native]::AttachThreadInput($curThread, $fgThread, $true)
[void][E2E.Native]::BringWindowToTop($h)
[void][E2E.Native]::SetForegroundWindow($h)
[void][E2E.Native]::AttachThreadInput($curThread, $fgThread, $false)
Start-Sleep -Milliseconds 1600

$rect = New-Object E2E.Native+RECT
[void][E2E.Native]::GetWindowRect($h, [ref]$rect)
Write-Host "window $($rect.Left),$($rect.Top) $($rect.Right - $rect.Left)x$($rect.Bottom - $rect.Top)"
Write-Host "fg before: $(Get-Info ([E2E.Native]::GetForegroundWindow()))"

# 1) click the VisualFx row to switch it ON
Click-Rel 600 664 $rect
Start-Sleep -Milliseconds 1500
Grab 'e2e-1-applied.png' $rect
Write-Host "fg after toggle: $(Get-Info ([E2E.Native]::GetForegroundWindow()))"

# 2) go to Rollback page (7th navigation button, index 6)
Click-Rel 112 404 $rect
Start-Sleep -Milliseconds 900
Grab 'e2e-2-rollback-ready.png' $rect

# 3) click "Roll back all changes"
Click-Rel 387 459 $rect
Start-Sleep -Milliseconds 1000
Grab 'e2e-3-confirm.png' $rect
Write-Host "fg confirm: $(Get-Info ([E2E.Native]::GetForegroundWindow()))"

# 4) press Enter to confirm rollback
[System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
Start-Sleep -Milliseconds 1600
Grab 'e2e-4-info.png' $rect
Write-Host "fg info: $(Get-Info ([E2E.Native]::GetForegroundWindow()))"

# 5) press Enter to close info dialog
[System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
Start-Sleep -Milliseconds 800
Grab 'e2e-5-done.png' $rect
Write-Host "fg done: $(Get-Info ([E2E.Native]::GetForegroundWindow()))"

$proc.Refresh()
Write-Host "app alive: $(-not $proc.HasExited)"
try { $proc.CloseMainWindow() | Out-Null; Start-Sleep -Milliseconds 500 } catch { }
if (-not $proc.HasExited) { try { $proc.Kill() } catch { } }
Write-Host 'closed'
