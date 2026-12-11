param([string]$key = "j")
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32Key {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
}
"@
$p = Get-Process | Where-Object { @("KenshiLike","KenshiLikeB") -contains $_.Name } | Select-Object -First 1
if ($p -eq $null -or $p.MainWindowHandle -eq [IntPtr]::Zero) { Write-Output "NO_WINDOW"; exit 1 }
$h = $p.MainWindowHandle
[Win32Key]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)
[Win32Key]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 120
if ([Win32Key]::IsIconic($h)) { [Win32Key]::ShowWindow($h, 9) | Out-Null }
[Win32Key]::ShowWindow($h, 5) | Out-Null
[Win32Key]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 900
$map = @{ "j"=0x4A; "f"=0x46; "tab"=0x09; "escape"=0x1B }
$code = $map[$key.ToLower()]
[Win32Key]::keybd_event($code, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 80
[Win32Key]::keybd_event($code, 0, 2, [UIntPtr]::Zero)
Write-Output "PRESSED $key"
