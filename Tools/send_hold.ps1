param([string]$holdKey = "w", [int]$ms = 3000, [switch]$withShift)
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32Hold {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
}
"@
$p = Get-Process | Where-Object { @("KenshiLike","KenshiLikeB") -contains $_.Name } | Select-Object -First 1
if ($p -eq $null -or $p.MainWindowHandle -eq [IntPtr]::Zero) { Write-Output "NO_WINDOW"; exit 1 }
$h = $p.MainWindowHandle
[Win32Hold]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)
[Win32Hold]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 120
if ([Win32Hold]::IsIconic($h)) { [Win32Hold]::ShowWindow($h, 9) | Out-Null }
[Win32Hold]::ShowWindow($h, 5) | Out-Null
[Win32Hold]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 900

# маппинг клавиши -> VK
$map = @{ "w"=0x57; "a"=0x41; "s"=0x53; "d"=0x44; "f5"=0x70 }
$code = $map[$holdKey.ToLower()]
if ($withShift) { [Win32Hold]::keybd_event(0x10, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 100 }
[Win32Hold]::keybd_event($code, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds $ms
[Win32Hold]::keybd_event($code, 0, 2, [UIntPtr]::Zero)
if ($withShift) { [Win32Hold]::keybd_event(0x10, 0, 2, [UIntPtr]::Zero) }
Write-Output "HELD $holdKey for $ms ms"
