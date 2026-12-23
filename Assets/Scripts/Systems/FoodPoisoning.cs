using UnityEngine;

/// <summary>
/// T-244: Пищевое отравление и просрочка (Kenshi). Испорченные продукты и вздутые
/// консервы опасны; навык и осмотр помогают распознать порчу, а отравление лечится
/// травами и отдыхом. Упрощённо:
/// — FoodPoisoning.Inspect(): осмотреть продукт (шанс распознать порчу 70%);
/// — счётчики: Inspected, Spoiled, Poisoned, Healed.
/// </summary>
public static class FoodPoisoning
{
    private static int _inspected;
    private static int _spoiled;
    private static int _poisoned;
    private static int _healed;

    /// <summary>Продуктов осмотрено.</summary>
    public static int Inspected => _inspected;
    /// <summary>Порчи обнаружено.</summary>
    public static int Spoiled => _spoiled;
    /// <summary>Отравлений.</summary>
    public static int Poisoned => _poisoned;
    /// <summary>Вылечено.</summary>
    public static int Healed => _healed;

    /// <summary>T-244: осмотреть продукт. Возвращает true, если порча распознана (70%).</summary>
    public static bool Inspect()
    {
        _inspected++;
        if (Random.value < 0.7f)
        {
            _spoiled++;
            Debug.Log($"[FoodPoisoning] порча обнаружена #{_spoiled}");
            return true;
        }
        Debug.Log("[FoodPoisoning] порча не распознана");
        return false;
    }

    /// <summary>T-244: отравление.</summary>
    public static void NotePoisoned()
    {
        _poisoned++;
        ControlsHint.Notice("🤢 Отравление! Нужны травы и отдых");
        Debug.Log($"[FoodPoisoning] отравление #{_poisoned}");
    }

    /// <summary>T-244: лечение отравления.</summary>
    public static void NoteHealed()
    {
        _healed++;
        Debug.Log($"[FoodPoisoning] лечение #{_healed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _inspected = 0;
        _spoiled = 0;
        _poisoned = 0;
        _healed = 0;
    }
}