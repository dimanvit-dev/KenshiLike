#!/usr/bin/env bash
# Сборка и запуск прототипа KenshiLike.
# Использование: bash Tools/build-and-run.sh
set -e
PROJ="E:/kenshi/unity"
UNITY="C:/Program Files/Unity/Hub/Editor/6000.6.0f1/Editor/Unity.exe"
OUT="$PROJ/Build/KenshiLike.exe"
LOG="$PROJ/Logs/build.log"

mkdir -p "$PROJ/Build" "$PROJ/Logs"

echo "[1/2] Batch-сборка Windows-билда..."
"$UNITY" -batchmode -quit -projectPath "$PROJ" -buildTarget Win -buildWindowsPlayer "$OUT" -logFile "$LOG"
RC=$?
if [ $RC -ne 0 ]; then
  echo "ОШИБКА сборки (exit $RC). Последние строки лога:"
  tail -n 20 "$LOG"
  exit $RC
fi

echo "[2/2] Запуск игры..."
"$OUT" &
echo "Игра запущена: $OUT"