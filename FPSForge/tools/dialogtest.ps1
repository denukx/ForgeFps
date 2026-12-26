param(
    [string]$OutDir = 'C:\Users\denuk\FPSForge\shots'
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
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr pid);
[DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
[DllImport("user32.dll")] public static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);
[DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder sb, int max);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder sb, int max);
public struct RECT { public int Left, Top, Right, Bottom; }
'@
}
function Show-ForegroundInfo([string]$tag) {
    $fh = [Shot.Native]::GetForegroundWindow()
    $sb = New-Object System.Text.StringBuilder 256
    [void][Shot.Native]::GetWindowText($fh, $sb, 256)
    $cb = New-Object System.Text.StringBuilder 256
    [void][Shot.Native]::GetClassName($fh, $cb, 256)
    Write-Host "$tag foreground: hwnd=$fh class=$($cb.ToString()) title=$($sb.ToString())"
}
[void][Shot.Native]::SetProcessDPIAware()
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

Get-Process -Name FPSForge -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 400

$proc = Start-Process -FilePath 'C:\Users\denuk\FPSForge\bin\FPSForge.exe' -ArgumentList @('--page=3') -PassThru
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $proc.Refresh()
    if ($proc.HasExited -or $proc.MainWindowHandle -ne [IntPtr]::Zero) { break }
}
if ($proc.HasExited) { throw "FPSForge exited early ($($proc.ExitCode))" }
$h = $proc.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { throw 'No main window' }
[void][Shot.Native]::ShowWindow($h, 6)
Start-Sleep -Milliseconds 250
[void][Shot.Native]::ShowWindow($h, 9)
Start-Sleep -Milliseconds 200
$fg0 = [Shot.Native]::GetForegroundWindow()
$fgThread = [Shot.Native]::GetWindowThreadProcessId($fg0, [IntPtr]::Zero)
$curThread = [Shot.Native]::GetCurrentThreadId()
[void][Shot.Native]::AttachThreadInput($curThread, $fgThread, $true)
[void][Shot.Native]::BringWindowToTop($h)
[void][Shot.Native]::SetForegroundWindow($h)
[void][Shot.Native]::AttachThreadInput($curThread, $fgThread, $false)
Start-Sleep -Milliseconds 1600

$rect = New-Object Shot.Native+RECT
[void][Shot.Native]::GetWindowRect($h, [ref]$rect)
$w = $rect.Right - $rect.Left; $hgt = $rect.Bottom - $rect.Top
Write-Host "window rect: $($rect.Left),$($rect.Top) ${w}x${hgt}"
Show-ForegroundInfo 'before-click'

# Click the "Reboot PC" maintenance row on the System page (relative 1020, 680)
[void][Shot.Native]::SetCursorPos($rect.Left + 1020, $rect.Top + 680)
Start-Sleep -Milliseconds 200
[Shot.Native]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 60
[Shot.Native]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 900

Show-ForegroundInfo 'after-click'
# Screenshot full window area (dialog sits over it)
$bmp = New-Object System.Drawing.Bitmap($w, $hgt)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
$g.Dispose()
$p1 = Join-Path $OutDir 'dialog-confirm.png'
$bmp.Save($p1, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "saved $p1"

# Cancel with Esc
[System.Windows.Forms.SendKeys]::SendWait('{ESC}')
Start-Sleep -Milliseconds 700
Show-ForegroundInfo 'after-esc'
$p2 = Join-Path $OutDir 'dialog-after-esc.png'
$bmp = New-Object System.Drawing.Bitmap($w, $hgt)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
$g.Dispose()
$bmp.Save($p2, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "saved $p2"

$proc.Refresh()
Write-Host "app alive after Esc: $(-not $proc.HasExited)"
try { $proc.CloseMainWindow() | Out-Null; Start-Sleep -Milliseconds 500 } catch { }
if (-not $proc.HasExited) { try { $proc.Kill() } catch { } }
Write-Host 'closed'
