using UnityEngine;

/// <summary>
/// T-194: Полевые операции и обезболивание (The Long Dark). Без лекаря можно остановить
/// кровотечение, наложить шину и использовать обезболивающие травы; процедуры занимают время
/// и требуют чистых бинтов. Упрощённо:
/// — FieldSurgery.Treat(): полевая операция (шанс успеха 60%);
/// — счётчики: Treatments, Successes.
/// </summary>
public static class FieldSurgery
{
    private static int _treatments;
    private static int _successes;
    private static int _failures;

    /// <summary>Операций проведено.</summary>
    public static int Treatments => _treatments;
    /// <summary>Успешных.</summary>
    public static int Successes => _successes;
    /// <summary>Провалов.</summary>
    public static int Failures => _failures;

    /// <summary>T-194: провести полевую операцию. Возвращает true, если успешно (60%).</summary>
    public static bool Treat()
    {
        if (Inventory.Get("бинт") < 1) { ControlsHint.Notice("🩹 Операция: нужен бинт"); return false; }

        Inventory.Remove("бинт", 1);
        _treatments++;

        if (Random.value < 0.6f)
        {
            _successes++;
            ControlsHint.Notice("🩹 Операция успешна: кровотечение остановлено");
            Debug.Log($"[FieldSurgery] успех #{_successes}");
            return true;
        }

        _failures++;
        ControlsHint.Notice("💀 Операция провалена");
        Debug.Log($"[FieldSurgery] провал #{_failures}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _treatments = 0;
        _successes = 0;
        _failures = 0;
    }
}