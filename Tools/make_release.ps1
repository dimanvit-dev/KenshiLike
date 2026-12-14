# Собирает переносимый архив Windows-сборки KenshiLike для GitHub Releases.
#
#   powershell -ExecutionPolicy Bypass -File Tools\make_release.ps1 -Version v0.4
#
# Почему Releases, а не коммит: GitHub не принимает файлы > 100 МБ в обычном пуше,
# а Build/ и так в .gitignore. Лимит одного ассета релиза — 2 ГБ.
#
# Требуется: собранный Build\KenshiLike.exe (Tools\build.ps1) и пройденный smoke.
# Результат: dist\KenshiLike-<version>-win64.zip + подсказка, как опубликовать.

param(
    [string]$Version = 'v0.4',
    [string]$Build = 'E:\kenshi\unity\Build',
    [string]$OutDir = 'E:\kenshi\unity\dist'
)

$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

if (-not (Test-Path (Join-Path $Build 'KenshiLike.exe'))) {
    Write-Host "[release] FATAL: нет $Build\KenshiLike.exe — сначала Tools\build.ps1" -ForegroundColor Red
    exit 1
}

# Что кладём в архив: сам игрок и его данные. Скриншоты, логи и отладочные PNG не нужны.
$items = @(
    'KenshiLike.exe',
    'KenshiLike_Data',
    'UnityPlayer.dll',
    'UnityCrashHandler64.exe',
    'UnityCrashHandler32.exe',
    'MonoBleedingEdge',
    'D3D12',
    'dstorage.dll',
    'dstoragecore.dll'
)

$staging = Join-Path $env:TEMP ('kenshilike-release-' + $Version)
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Path $staging | Out-Null

$copied = 0
foreach ($name in $items) {
    $src = Join-Path $Build $name
    if (-not (Test-Path $src)) { Write-Host "[release] пропуск (нет): $name" -ForegroundColor Yellow; continue }
    Copy-Item $src -Destination $staging -Recurse -Force
    $copied++
}

# Короткая инструкция рядом с игрой
$readme = @"
KenshiLike $Version (Windows x64)
=================================
Запуск: KenshiLike.exe (Unity 6, DirectX 12).

Управление:
  WASD / Shift / Space  — движение, бег, прыжок
  ЛКМ / X / V / C       — удар, сильный удар, уклонение, блок-парирование
  H / B                 — перевязка бинтом, еда
  Tab / K / P           — снаряжение, крафт и ремонт, статистика
  M / N                 — мини-карта, большая карта (ЛКМ — метка)
  E / F / G / J         — диалог, взаимодействие, найм, журнал
  Y / F1 / F3 / ESC     — автопилот, помощь, FPS, пауза и настройки (включая видео)

Сохранения: %USERPROFILE%\AppData\LocalLow\KenshiLike\KenshiLike\save*.json
Флаги: -skipmenu (сразу в игру), -autopilot (герой играет сам), -newgame.
"@
Set-Content -Path (Join-Path $staging 'README.txt') -Value $readme -Encoding UTF8

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$zip = Join-Path $OutDir ("KenshiLike-$Version-win64.zip")
if (Test-Path $zip) { Remove-Item $zip -Force }

Write-Host "[release] упаковка $copied элементов -> $zip"
Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip -CompressionLevel Optimal
Remove-Item $staging -Recurse -Force

$size = (Get-Item $zip).Length / 1MB
Write-Host ("[release] готово: {0} ({1:N1} МБ)" -f $zip, $size) -ForegroundColor Green
Write-Host ""
Write-Host "Опубликовать можно двумя способами:" -ForegroundColor Cyan
Write-Host "  1) Веб: GitHub -> Releases -> Draft a new release -> tag $Version -> приложить архив."
Write-Host "  2) CLI (если установлен gh и выполнен gh auth login):"
Write-Host "     gh release create $Version `"$zip`" --title `"KenshiLike $Version`" --notes `"Прототип в духе Kenshi`""
