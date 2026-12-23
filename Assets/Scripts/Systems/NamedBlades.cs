using UnityEngine;

/// <summary>
/// T-229: Именные кузнечные клинки (Kenshi/Bannerlord). Из редких материалов куётся
/// уникальное оружие с именем и гравировкой; оно получает славу и особые свойства
/// по мере побед. Упрощённо:
/// — NamedBlades.Forge(): выковать именной клинок (тратит редкий материал);
/// — счётчики: Forged, Victories.
/// </summary>
public static class NamedBlades
{
    private static int _forged;
    private static int _victories;
    private static int _materialsUsed;

    /// <summary>Клинков выковано.</summary>
    public static int Forged => _forged;
    /// <summary>Побед одержано.</summary>
    public static int Victories => _victories;
    /// <summary>Материалов использовано.</summary>
    public static int MaterialsUsed => _materialsUsed;

    /// <summary>T-229: выковать именной клинок. Возвращает true, если выкован.</summary>
    public static bool Forge()
    {
        // Требуется редкий материал ×2
        if (Inventory.Get("редкий материал") < 2) { ControlsHint.Notice("⚔️ Кузня: нужен редкий материал ×2"); return false; }

        Inventory.Remove("редкий материал", 2);
        _forged++;
        _materialsUsed += 2;
        ControlsHint.Notice("⚔️ Именной клинок выкован");
        Debug.Log($"[NamedBlades] клинок #{_forged}");
        return true;
    }

    /// <summary>T-229: победа именованным клинком.</summary>
    public static void NoteVictory()
    {
        _victories++;
        Debug.Log($"[NamedBlades] победа #{_victories}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _forged = 0;
        _victories = 0;
        _materialsUsed = 0;
    }
}