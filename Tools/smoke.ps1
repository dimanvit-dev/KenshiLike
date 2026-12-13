# Runtime smoke test for KenshiLike: launch the built player, wait, optionally take a
# screenshot of the primary screen, then inspect the player log for exceptions and the
# world diagnostics written by GameBootstrap.Diagnose.
#
#   powershell -ExecutionPolicy Bypass -File Tools\smoke.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\smoke.ps1 -Seconds 40 -KeepRunning
#   powershell -ExecutionPolicy Bypass -File Tools\smoke.ps1 -Exe E:\kenshi\unity-equip\Build\KenshiLike.exe
#
# Screenshot (unless -NoShot) goes to <exeDir>\Screenshots\shot.png; override with -Shot.
# Exit code: 0 = clean run (no exceptions, [DIAG] seen), 1 = problems, 2 = infrastructure problem.

param(
    [string]$Exe = 'E:\kenshi\unity\Build\KenshiLike.exe',
    [int]$Seconds = 25,
    [string]$Log = '',
    [string]$Shot = '',
    [string]$GameArgs = '-skipmenu',
    [switch]$NoShot,
    [switch]$KeepRunning
)

$ErrorActionPreference = 'Stop'

# Console may be cp866; keep Cyrillic log lines readable
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

if (-not (Test-Path $Exe)) {
    Write-Host "[smoke] FATAL: player not found: $Exe" -ForegroundColor Red
    exit 2
}

$exeDir = Split-Path $Exe
$baseName = [System.IO.Path]::GetFileNameWithoutExtension($Exe)
if ([string]::IsNullOrEmpty($Log)) { $Log = Join-Path $exeDir 'Logs\player.log' }
if ([string]::IsNullOrEmpty($Shot)) { $Shot = Join-Path $exeDir 'Screenshots\shot.png' }
New-Item -ItemType Directory -Force -Path (Split-Path $Log) | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path $Shot) | Out-Null

# A stale instance would keep the log locked and steal the screenshot.
Get-Process -Name $baseName -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "[smoke] stopping stale $baseName (pid $($_.Id))"
    $_.Kill()
    $_.WaitForExit(5000) | Out-Null
}

if (Test-Path $Log) { Remove-Item $Log -Force }

Write-Host "[smoke] starting $Exe"
$argList = @('-logFile', "`"$Log`"", '-screen-width', '1600', '-screen-height', '900', '-screen-fullscreen', '0')
if ($GameArgs) { $argList += $GameArgs.Split(' ') }
$proc = Start-Process -FilePath $Exe -ArgumentList $argList -PassThru
Start-Sleep -Seconds $Seconds

if ($proc.HasExited) {
    Write-Host "[smoke] FATAL: player exited early (code $($proc.ExitCode))" -ForegroundColor Red
    if (Test-Path $Log) { Get-Content $Log -Tail 30 }
    exit 1
}

if (-not $NoShot) {
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    Add-Type @"
using System;
using System.Runtime.InteropServices;
public class SmokeWin32 {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
}
"@
    $proc.Refresh()
    $h = $proc.MainWindowHandle
    if ($h -ne [IntPtr]::Zero) {
        # Alt tap defeats Windows focus-stealing prevention, then focus the window.
        [SmokeWin32]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)
        [SmokeWin32]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 150
        if ([SmokeWin32]::IsIconic($h)) { [SmokeWin32]::ShowWindow($h, 9) | Out-Null }
        [SmokeWin32]::ShowWindow($h, 5) | Out-Null
        [SmokeWin32]::SetForegroundWindow($h) | Out-Null
        Start-Sleep -Milliseconds 900
    }
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $gfx = [System.Drawing.Graphics]::FromImage($bmp)
    $gfx.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $bmp.Save($Shot, [System.Drawing.Imaging.ImageFormat]::Png)
    $gfx.Dispose(); $bmp.Dispose()
    Write-Host "[smoke] screenshot: $Shot"
}

$text = ''
if (Test-Path $Log) { $text = Get-Content $Log -Raw -Encoding UTF8 }
else { Write-Host "[smoke] WARN: player log not found: $Log" -ForegroundColor Yellow }

$exceptions = @()
$diag = @()
if ($text) {
    $exceptions = [regex]::Matches($text, '(?m)^.*(Exception|NullReference|error CS|Shader error|Failed to).*$') |
        ForEach-Object { $_.Value } | Select-Object -Unique
    $diag = [regex]::Matches($text, '(?m)^.*\[DIAG\].*$') | ForEach-Object { $_.Value }
}

$code = 0
if ($exceptions.Count -gt 0) {
    Write-Host "[smoke] PROBLEMS:" -ForegroundColor Red
    $exceptions | Select-Object -First 25 | ForEach-Object { Write-Host "  $_" }
    $code = 1
} else {
    Write-Host "[smoke] no exceptions in log"
}

if ($diag.Count -gt 0) { Write-Host "[smoke] $($diag[-1])" }
else { Write-Host "[smoke] WARN: no [DIAG] line - world may be broken" -ForegroundColor Yellow; $code = 1 }

if (-not $KeepRunning) {
    Get-Process -Name $baseName -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill() }
    Write-Host "[smoke] player stopped"
} else {
    Write-Host "[smoke] player kept running (pid $($proc.Id))"
}

exit $code

