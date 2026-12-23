using UnityEngine;

/// <summary>
/// T-206: Каперские грамоты (Mount & Blade). Фракция выдаёт грамоту на официальные
/// рейды против караванов врага: доля добычи, репутация, но и ответные меры пострадавших.
/// Упрощённо:
/// — Privateers.ObtainLetter(): получить грамоту (шанс 70%: успех);
/// — счётчики: Letters, Raids, Retaliation.
/// </summary>
public static class Privateers
{
    private static int _letters;
    private static int _raids;
    private static int _retaliation;
    private static int _plunder;

    /// <summary>Грамот получено.</summary>
    public static int Letters => _letters;
    /// <summary>Рейдов совершено.</summary>
    public static int Raids => _raids;
    /// <summary>Ответных мер.</summary>
    public static int Retaliation => _retaliation;
    /// <summary>Добычи получено.</summary>
    public static int Plunder => _plunder;

    /// <summary>T-206: получить каперскую грамоту. Возвращает true, если получена (70%).</summary>
    public static bool ObtainLetter()
    {
        if (Random.value < 0.7f)
        {
            _letters++;
            ControlsHint.Notice("📜 Каперская грамота получена!");
            Debug.Log($"[Privateers] грамота #{_letters}");
            return true;
        }

        ControlsHint.Notice("❌ Грамота отказана");
        Debug.Log("[Privateers] отказ");
        return false;
    }

    /// <summary>T-206: совершить рейд (требует грамоту).</summary>
    public static bool Raid()
    {
        if (_letters <= 0) { ControlsHint.Notice("📜 Нет грамоты"); return false; }

        _raids++;
        int gold = Random.Range(30, 100);
        Inventory.Add("золото", gold, false);
        _plunder += gold;
        ControlsHint.Notice($"⚔️ Рейд совершён: +{gold} золота");
        Debug.Log($"[Privateers] рейд #{_raids}: +{gold}");

        // Ответные меры: 30%
        if (Random.value < 0.3f)
        {
            _retaliation++;
            ControlsHint.Notice("⚔️ Ответные меры врага!");
            Debug.Log($"[Privateers] ответные меры #{_retaliation}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _letters = 0;
        _raids = 0;
        _retaliation = 0;
        _plunder = 0;
    }
}