using UnityEngine;

/// <summary>
/// T-210: Особые стрелы и болты (Mount & Blade). Бронебойные, ядовитые и зажигательные
/// наконечники изготавливаются из редких материалов и дают разные эффекты против брони
/// и зверей. Упрощённо:
/// — SpecialArrows.Craft(type): создать specials arrows (тратит редкие материалы);
/// — счётчики: Crafted, byType.
/// </summary>
public static class SpecialArrows
{
    public enum ArrowType { ArmorPiercing, Poisoned, Incendiary }

    private static int _armorPiercing;
    private static int _poisoned;
    private static int _incendiary;
    private static int _materialsUsed;

    /// <summary>Бронебойных создано.</summary>
    public static int ArmorPiercing => _armorPiercing;
    /// <summary>Ядовитых создано.</summary>
    public static int Poisoned => _poisoned;
    /// <summary>Зажигательных создано.</summary>
    public static int Incendiary => _incendiary;
    /// <summary>Материалов использовано.</summary>
    public static int MaterialsUsed => _materialsUsed;

    /// <summary>T-210: создать особые стрелы. Возвращает true, если создано.</summary>
    public static bool Craft(ArrowType type)
    {
        // Требуется редкий материал ×2
        if (Inventory.Get("редкий материал") < 2) { ControlsHint.Notice("🏹 Нужен редкий материал ×2"); return false; }

        Inventory.Remove("редкий материал", 2);
        _materialsUsed += 2;

        switch (type)
        {
            case ArrowType.ArmorPiercing: _armorPiercing++; ControlsHint.Notice("🏹 Бронебойные стрелы созданы"); break;
            case ArrowType.Poisoned: _poisoned++; ControlsHint.Notice("🏹 Ядовитые стрелы созданы"); break;
            case ArrowType.Incendiary: _incendiary++; ControlsHint.Notice("🏹 Зажигательные стрелы созданы"); break;
        }

        Debug.Log($"[SpecialArrows] стрелы: {type}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _armorPiercing = 0;
        _poisoned = 0;
        _incendiary = 0;
        _materialsUsed = 0;
    }
}