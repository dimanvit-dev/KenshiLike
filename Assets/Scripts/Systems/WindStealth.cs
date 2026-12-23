using UnityEngine;

/// <summary>
/// T-198: Ветер и запах: скрытность против зверей (The Long Dark). Звери чуют героя по ветру
/// и запаху еды; можно подходить с подветренной стороны, прятать припасы и использовать дым
/// или воду для маскировки. Упрощённо:
/// — WindStealth.Move(): движение (шанс скрытности 60%);
/// — счётчики: Moved, Detected.
/// </summary>
public static class WindStealth
{
    private static int _moved;
    private static int _detected;
    private static int _masked;

    /// <summary>Перемещений.</summary>
    public static int Moved => _moved;
    /// <summary>Обнаружено.</summary>
    public static int Detected => _detected;
    /// <summary>Замаскировано.</summary>
    public static int Masked => _masked;

    /// <summary>T-198: двигаться скрытно. Возвращает true, если скрытность успешна (60%).</summary>
    public static bool Move()
    {
        _moved++;

        if (Random.value < 0.6f)
        {
            _masked++;
            Debug.Log($"[WindStealth] скрытность #{_masked}");
            return true;
        }

        _detected++;
        ControlsHint.Notice("🐺 Зверь учуял героя!");
        Debug.Log($"[WindStealth] обнаружение #{_detected}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _moved = 0;
        _detected = 0;
        _masked = 0;
    }
}