# M39: запуск бота-игрока (PlaytestBot) для тестирования игры «игрой».
# Бот сам играет: идёт/бежит, прыгает, уклоняется, ест, сражается, лечится,
# следит за исключениями/FPS/зависаниями и пишет Build\Logs\playbot_report.txt.
#
#   powershell -ExecutionPolicy Bypass -File Tools\playtest.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\playtest.ps1 -Seconds 60
#   powershell -ExecutionPolicy Bypass -File Tools\playtest.ps1 -ExtraArgs '-skiptutorial'
#   powershell -ExecutionPolicy Bypass -File Tools\playtest.ps1 -Exe E:\kenshi\unity\Build\KenshiLike.exe
#
# Exit code: 0 = бот прошёл все проверки (ok=True), 1 = есть FAIL/ok=False, 2 = инфраструктура.

param(
    [string]$Exe = 'E:\kenshi\unity\Build\KenshiLike.exe',
    [int]$Seconds = 45,
    [string]$Log = '',
    [string]$ExtraArgs = '',
    [switch]$KeepRunning,
    [int]$TimeoutSeconds = 0
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

if (-not (Test-Path $Exe)) {
    Write-Host "[playtest] FATAL: player not found: $Exe" -ForegroundColor Red
    exit 2
}

$exeDir = Split-Path $Exe
if ([string]::IsNullOrEmpty($Log)) { $Log = Join-Path $exeDir 'Logs\playtest.log' }
New-Item -ItemType Directory -Force -Path (Split-Path $Log) | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $exeDir 'Logs') | Out-Null

# Останавливаем старые экземпляры, чтобы они не держали лог и не мешали FPS
Get-Process KenshiLike -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill() } catch { } }
Start-Sleep -Milliseconds 400
if (Test-Path $Log) { Remove-Item $Log -Force -ErrorAction SilentlyContinue }
$report = Join-Path $exeDir 'Logs\playbot_report.txt'
if (Test-Path $report) { Remove-Item $report -Force -ErrorAction SilentlyContinue }

$argList = @(
    '-logFile', "`"$Log`"",
    '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0',
    '-skipmenu', '-newgame', '-playtestbot', '-playbotseconds', "$Seconds"
)
if ($ExtraArgs) { $argList += $ExtraArgs.Split(' ') }

if ($TimeoutSeconds -le 0) { $TimeoutSeconds = $Seconds + 90 }
Write-Host "[playtest] starting $Exe (duration ${Seconds}s, timeout ${TimeoutSeconds}s)"
$proc = Start-Process -FilePath $Exe -ArgumentList $argList -PassThru

$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
$exited = $false
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 500
    $proc.Refresh()
    if ($proc.HasExited) { $exited = $true; break }
}
if (-not $exited) {
    Write-Host "[playtest] timeout ${TimeoutSeconds}s — остановка процесса" -ForegroundColor Red
    if (-not $KeepRunning) { try { $proc.Kill() } catch { } }
    Start-Sleep -Milliseconds 500
}

$logText = ''
if (Test-Path $Log) {
    try {
        $fs = [IO.File]::Open($Log, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
        $sr = New-Object IO.StreamReader($fs, [Text.Encoding]::UTF8)
        $logText = $sr.ReadToEnd()
        $sr.Close(); $fs.Close()
    } catch { $logText = Get-Content $Log -Raw -Encoding UTF8 -ErrorAction SilentlyContinue }
}

$botLines = @()
if ($logText) { $botLines = @($logText -split "`n" | Where-Object { $_ -match '\[PlayBot\]' } | ForEach-Object { ($_ -replace "`r", '').Trim() }) }
$botLines | ForEach-Object { Write-Host $_ }

$okLine = $botLines | Where-Object { $_ -match '\[PlayBot\] итог: ok=(True|False)' } | Select-Object -Last 1
$exLines = @()
if ($logText) { $exLines = @($logText -split "`n" | Where-Object { $_ -match 'Exception|NullReference' } | Select-Object -First 3) }

Write-Host "[playtest] report: $report"
if (Test-Path $report) {
    Get-Content $report -Encoding UTF8 | ForEach-Object { Write-Host "  $_" }
}

if (-not $okLine) {
    Write-Host "[playtest] FAIL: нет строки '[PlayBot] итог' (процесс завершился аварийно?)" -ForegroundColor Red
    if ($exLines.Count -gt 0) { $exLines | ForEach-Object { Write-Host "  $_" -ForegroundColor Red } }
    exit 1
}

if ($okLine -match 'ok=True') {
    if ($exLines.Count -gt 0) {
        Write-Host "[playtest] FAIL: в логе есть исключения" -ForegroundColor Red
        exit 1
    }
    Write-Host "[playtest] OK" -ForegroundColor Green
    exit 0
}

Write-Host "[playtest] FAIL" -ForegroundColor Red
exit 1
