Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32Act {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int n);
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
}
"@
$p = Get-Process | Where-Object { @("KenshiLike","KenshiLikeB") -contains $_.Name } | Select-Object -First 1
if ($p -ne $null -and $p.MainWindowHandle -ne [IntPtr]::Zero) {
  $h = $p.MainWindowHandle
  # Эмуляция нажатия Alt снимает блокировку смены переднего плана (focus stealing prevention)
  [Win32Act]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero)
  [Win32Act]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
  Start-Sleep -Milliseconds 120
  if ([Win32Act]::IsIconic($h)) { [Win32Act]::ShowWindow($h, 9) | Out-Null }
  [Win32Act]::ShowWindow($h, 5) | Out-Null
  [Win32Act]::SetForegroundWindow($h) | Out-Null
  Start-Sleep -Milliseconds 900
} else {
  Write-Output "NO_WINDOW"
  exit 1
}
$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
$gfx = [System.Drawing.Graphics]::FromImage($bmp)
$gfx.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$shotDir = Join-Path $PSScriptRoot '..\Build\Screenshots'
New-Item -ItemType Directory -Force -Path $shotDir | Out-Null
$bmp.Save((Join-Path $shotDir 'front_shot_b.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$gfx.Dispose(); $bmp.Dispose()
Write-Output "OK"