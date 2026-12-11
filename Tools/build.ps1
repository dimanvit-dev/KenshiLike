# Batch build for KenshiLike (Unity 6000.6.0f1).
# Serializes Unity builds across agents with a named mutex, because Unity locks
# the project folder: two concurrent batch builds corrupt Library or fail.
#
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Project E:\kenshi\agentB
#   powershell -ExecutionPolicy Bypass -File Tools\build.ps1 -Run
#
# Exit code: 0 = green build, 1 = compiler errors / build failed, 2 = infrastructure problem.

param(
    [string]$Project = 'E:\kenshi\unity',
    [string]$Out = '',
    [switch]$Run,
    [int]$TimeoutMinutes = 20
)

$ErrorActionPreference = 'Stop'
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe'

if (-not (Test-Path $unity)) {
    Write-Host "[build] FATAL: Unity editor not found: $unity" -ForegroundColor Red
    exit 2
}
if (-not (Test-Path (Join-Path $Project 'Assets'))) {
    Write-Host "[build] FATAL: not a Unity project: $Project" -ForegroundColor Red
    exit 2
}

if ([string]::IsNullOrEmpty($Out)) { $Out = Join-Path $Project 'Build\KenshiLike.exe' }
$log = Join-Path $Project 'Logs\build.log'
New-Item -ItemType Directory -Force -Path (Split-Path $Out) | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null

$mutex = New-Object System.Threading.Mutex($false, 'Global\KenshiLikeUnityBuild')
$sw = [System.Diagnostics.Stopwatch]::StartNew()
Write-Host "[build] queueing (mutex Global\KenshiLikeUnityBuild)..."

$acquired = $false
try {
    $acquired = $mutex.WaitOne([TimeSpan]::FromMinutes($TimeoutMinutes))
} catch [System.Threading.AbandonedMutexException] {
    $acquired = $true   # previous build process died while holding it
}

if (-not $acquired) {
    Write-Host "[build] FATAL: build queue timeout ($TimeoutMinutes min)" -ForegroundColor Red
    exit 2
}

$code = 1
try {
    if (Test-Path $log) { Remove-Item $log -Force }
    Write-Host "[build] $Project -> $Out"

    $unityArgs = @(
        '-batchmode', '-quit',
        '-projectPath', "`"$Project`"",
        '-buildTarget', 'Win',
        '-buildWindowsPlayer', "`"$Out`"",
        '-logFile', "`"$log`""
    )

    $proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru -Wait -WindowStyle Hidden
    $proc.Refresh()

    $logText = ''
    if (Test-Path $log) { $logText = Get-Content $log -Raw -Encoding UTF8 }
    $errors = @()
    if ($logText) {
        $errors = [regex]::Matches($logText, '(?m)^.*error CS\d+:.*$') | ForEach-Object { $_.Value } | Select-Object -Unique
    }

    if ($errors.Count -gt 0) {
        Write-Host "[build] COMPILER ERRORS:" -ForegroundColor Red
        $errors | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
        if ($errors.Count -gt 40) { Write-Host ("  ... +{0} more (see {1})" -f ($errors.Count - 40), $log) }
        $code = 1
    }
    elseif ($logText -match 'Build Failed|Scripts have compiler errors') {
        Write-Host "[build] BUILD FAILED (see $log)" -ForegroundColor Red
        $code = 1
    }
    else {
        $done = [regex]::Match($logText, '(?m)^Build Finished, Result: .*$').Value
        if ($done) { Write-Host "[build] OK $done" } else { Write-Host "[build] OK (no 'Build Finished' marker; check $log)" }
        $code = 0
    }
}
catch {
    Write-Host "[build] EXCEPTION: $($_.Exception.Message)" -ForegroundColor Red
    $code = 2
}
finally {
    try { $mutex.ReleaseMutex() } catch { }
    $mutex.Dispose()
}

Write-Host ("[build] elapsed {0:N1}s" -f $sw.Elapsed.TotalSeconds)

# Unity stores assets in <exe name>_Data. If the exe was renamed by hand (or copied),
# the player fails with "There should be 'X_Data' folder next to the executable".
# Fix automatically: rename the product data folder to match the exe name.
if ($code -eq 0) {
    $exeBase = [System.IO.Path]::GetFileNameWithoutExtension($Out)
    $exeDir = Split-Path $Out
    $dataDir = Join-Path $exeDir ($exeBase + '_Data')
    if (-not (Test-Path $dataDir)) {
        $productData = Join-Path $exeDir 'KenshiLike_Data'
        if (Test-Path $productData) {
            Rename-Item -Path $productData -NewName ($exeBase + '_Data')
            Write-Host "[build] FIXED: data folder renamed to match exe -> $dataDir"
        }
        else {
            Write-Host "[build] WARN: no '$(exeBase)_Data' next to $Out - the player will not start" -ForegroundColor Yellow
        }
    }
}

if ($code -eq 0 -and $Run) {
    Write-Host "[build] launching $Out"
    Start-Process -FilePath $Out | Out-Null
}

exit $code

