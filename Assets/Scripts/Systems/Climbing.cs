using UnityEngine;

/// <summary>
/// T-251: Скалолазание и верёвки (Kenshi/Bannerlord). Верёвка и крюки позволяют взбираться
/// по скалам и уступам, открывая вертикальные тропы, тайники и обходные пути. Упрощённо:
/// — Climbing.Climb(): взобраться (тратит верёвку);
/// — счётчики: Climbed.
/// </summary>
public static class Climbing
{
    private static int _climbed;
    private static int _ropesUsed;

    /// <summary>Взятий.</summary>
    public static int Climbed => _climbed;
    /// <summary>Верёвок использовано.</summary>
    public static int RopesUsed => _ropesUsed;

    /// <summary>T-251: взобраться по скале. Возвращает true, если взобрался.</summary>
    public static bool Climb()
    {
        // Требуется верёвка ×1
        if (Inventory.Get("верёвка") < 1) { ControlsHint.Notice("🧗 Нужна верёвка"); return false; }

        Inventory.Remove("верёвка", 1);
        _climbed++;
        _ropesUsed++;
        ControlsHint.Notice("🧗 Вертикальная тропа открыта");
        Debug.Log($"[Climbing] взятие #{_climbed}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _climbed = 0;
        _ropesUsed = 0;
    }
}