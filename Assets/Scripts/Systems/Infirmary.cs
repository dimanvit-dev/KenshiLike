using UnityEngine;

/// <summary>
/// T-219: Лазарет и койки (Kenshi/Bannerlord). Отдельные койки для раненых спутников
/// ускоряют лечение и снижают риск осложнений, но требуют бинтов, трав и присмотра.
/// Упрощённо:
/// — Infirmary.Setup(): организовать лазарет (тратит бинты/травы);
/// — счётчики: Setups, Healed.
/// </summary>
public static class Infirmary
{
    private static int _setups;
    private static int _healed;
    private static int _bandagesUsed;
    private static int _herbsUsed;

    /// <summary>Лазаретов организовано.</summary>
    public static int Setups => _setups;
    /// <summary>Вылечено.</summary>
    public static int Healed => _healed;
    /// <summary>Бинтов использовано.</summary>
    public static int BandagesUsed => _bandagesUsed;
    /// <summary>Трав использовано.</summary>
    public static int HerbsUsed => _herbsUsed;

    /// <summary>T-219: организовать лазарет. Возвращает true, если организован.</summary>
    public static bool Setup()
    {
        // Требуется бинт ×2 и травы ×1
        if (Inventory.Get(Healing.BandageItem) < 2) { ControlsHint.Notice("🏥 Лазарет: нужны бинты ×2"); return false; }
        if (Inventory.Get("трава") < 1) { ControlsHint.Notice("🏥 Лазарет: нужны травы"); return false; }

        Inventory.Remove(Healing.BandageItem, 2);
        Inventory.Remove("трава", 1);
        _setups++;
        _bandagesUsed += 2;
        _herbsUsed++;
        ControlsHint.Notice("🏥 Лазарет организован");
        Debug.Log($"[Infirmary] лазарет #{_setups}");
        return true;
    }

    /// <summary>T-219: раненый вылечен в лазарете.</summary>
    public static void NoteHealed()
    {
        _healed++;
        Debug.Log($"[Infirmary] healed #{_healed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _setups = 0;
        _healed = 0;
        _bandagesUsed = 0;
        _herbsUsed = 0;
    }
}