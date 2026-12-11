param([string]$keys = "{F5}", [string]$ProcName = "KenshiLike")
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win2 {
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
"@
$p = Get-Process $ProcName -ErrorAction SilentlyContinue
if ($p -ne $null -and $p.MainWindowHandle -ne [IntPtr]::Zero) {
  [Win2]::ShowWindow($p.MainWindowHandle, 5) | Out-Null
  [Win2]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
  Start-Sleep -Milliseconds 800
  [System.Windows.Forms.SendKeys]::SendWait($keys)
  Start-Sleep -Milliseconds 400
  Write-Output "SENT"
} else {
  Write-Output "NO_WINDOW"
}
