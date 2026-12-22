using UnityEngine;

/// <summary>
/// T-148: Модернизация снаряжения у техника (S.T.A.L.K.E.R.). Техник в городе или на
/// стоянке за детали и золото ставит модули на оружие и броню. Упрощённо:
/// — Technician.Modify(weapon, module): модуль установлен (тратит детали + золото);
/// — модули: прицел (+точность), дульный тормоз (−отдача), броня (+защита);
/// — счётчики: Modifications, byType.
/// </summary>
public static class Technician
{
    public enum ModuleType { Scope, MuzzleBrake, ArmorPlate }

    private static int _scopes;
    private static int _muzzleBrakes;
    private static int _armorPlates;

    /// <summary>Прицелов установлено.</summary>
    public static int Scopes => _scopes;
    /// <summary>Дульных тормозов.</summary>
    public static int MuzzleBrakes => _muzzleBrakes;
    /// <summary>Бронировых пластин.</summary>
    public static int ArmorPlates => _armorPlates;

    /// <summary>T-148: установить модуль. Возвращает true, если успешно (тратит детали + золото).</summary>
    public static bool Modify(ModuleType module)
    {
        // Требуется деталь ×1 и золото ×50
        if (Inventory.Get("деталь") < 1) { ControlsHint.Notice("🔧 Техник: нужна деталь"); return false; }
        if (Inventory.Get("золото") < 50) { ControlsHint.Notice("🔧 Техник: нужно 50 золота"); return false; }

        Inventory.Remove("деталь", 1);
        Inventory.Remove("золото", 50);

        switch (module)
        {
            case ModuleType.Scope: _scopes++; ControlsHint.Notice("🔫 Прицел установлен: +точность"); break;
            case ModuleType.MuzzleBrake: _muzzleBrakes++; ControlsHint.Notice("🔫 Дульный тормоз: −отдача"); break;
            case ModuleType.ArmorPlate: _armorPlates++; ControlsHint.Notice("🛡️ Броня усилена: +защита"); break;
        }

        Debug.Log($"[Technician] модуль: {module}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _scopes = 0;
        _muzzleBrakes = 0;
        _armorPlates = 0;
    }
}