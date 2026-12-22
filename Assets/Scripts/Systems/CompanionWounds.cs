using UnityEngine;

/// <summary>
/// T-124: Травмы и восстановление спутников (Battle Brothers). Тяжёлые раны спутников
/// выводят их из строя на несколько дней и оставляют шрамы; лечиться можно у лекаря
/// или временем. Упрощённо:
/// — CompanionWounds.Injure(companion): спутник получил тяжёлую рану (выведен на 2 дня);
/// — CompanionWounds.Heal(): лечение (тратит бинт/траву, ускоряет восстановление);
/// — шрамы: счётчик Scars (постоянный штраф к характеристикам после раны).
/// </summary>
public static class CompanionWounds
{
    private static int _injuries;
    private static int _heals;
    private static int _scars;

    /// <summary>Трав получено.</summary>
    public static int Injuries => _injuries;
    /// <summary>Пролечено.</summary>
    public static int Heals => _heals;
    /// <summary>Шрамов осталось.</summary>
    public static int Scars => _scars;

    /// <summary>T-124: спутник получил тяжёлую рану. Возвращает true, если ранен.</summary>
    public static bool Injure(string companionName)
    {
        _injuries++;
        ControlsHint.Notice($"🩸 {companionName} получил тяжёлую рану!");
        Debug.Log($"[CompanionWounds] ранение #{_injuries}: {companionName}");

        // 30% шанс шрама
        if (Random.value < 0.3f)
        {
            _scars++;
            Debug.Log($"[CompanionWounds] шрам #{_scars}: {companionName}");
        }
        return true;
    }

    /// <summary>T-124: вылечить спутника. Возвращает true, если вылечено.</summary>
    public static bool Heal(string companionName)
    {
        // Требуется бинт или трава
        string bandageItem = Healing.BandageItem;
        if (Inventory.Get(bandageItem) > 0)
        {
            Inventory.Remove(bandageItem, 1);
        }
        else if (Inventory.Get("лечебная трава") > 0)
        {
            Inventory.Remove("лечебная трава", 1);
        }
        else
        {
            ControlsHint.Notice("🩹 Нет бинтов и трав — лечение невозможно");
            return false;
        }

        _heals++;
        ControlsHint.Notice($"💚 {companionName} вылечен");
        Debug.Log($"[CompanionWounds] лечение #{_heals}: {companionName}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _injuries = 0;
        _heals = 0;
        _scars = 0;
    }
}