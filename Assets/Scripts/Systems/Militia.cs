using UnityEngine;

/// <summary>
/// T-207: Ополчение поселений (Mount & Blade). Можно тренировать и вооружать ополчение
/// города или своего лагеря: оно помогает отражать рейды, но требует припасов и платы.
/// Упрощённо:
/// — Militia.Train(): тренировать ополчение (тратит припасы и золото);
/// — счётчики: Trained, Raids.
/// </summary>
public static class Militia
{
    private static int _trained;
    private static int _raids;
    private static int _goldCost;
    private static int _foodCost;

    /// <summary>Ополчения тренировано.</summary>
    public static int Trained => _trained;
    /// <summary>Рейдов отражено.</summary>
    public static int Raids => _raids;
    /// <summary>Золота потрачено.</summary>
    public static int GoldCost => _goldCost;
    /// <summary>Еды потрачено.</summary>
    public static int FoodCost => _foodCost;

    /// <summary>T-207: тренировать ополчение. Возвращает true, если тренировка удалась.</summary>
    public static bool Train()
    {
        int goldCost = 20;
        int foodCost = 10;
        if (Inventory.Get("золото") < goldCost) { ControlsHint.Notice("🛡️ Ополчение: нужно 20 золота"); return false; }
        if (Inventory.Get("еда") < foodCost) { ControlsHint.Notice("🛡️ Ополчение: нужно 10 еды"); return false; }

        Inventory.Remove("золото", goldCost);
        Inventory.Remove("еда", foodCost);
        _trained++;
        _goldCost += goldCost;
        _foodCost += foodCost;
        ControlsHint.Notice("🛡️ Ополчение тренируется...");
        Debug.Log($"[Militia] ополчение #{_trained}: потратил {goldCost} золота, {foodCost} еды");
        return true;
    }

    /// <summary>T-207: рейд отражён ополчением.</summary>
    public static void NoteRaid()
    {
        _raids++;
        ControlsHint.Notice("⚔️ Ополчение отразило рейд!");
        Debug.Log($"[Militia] рейд #{_raids}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _trained = 0;
        _raids = 0;
        _goldCost = 0;
        _foodCost = 0;
    }
}