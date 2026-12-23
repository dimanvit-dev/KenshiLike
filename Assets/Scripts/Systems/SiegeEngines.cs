using UnityEngine;

/// <summary>
/// T-202: Осадные орудия (Mount & Blade). Можно строить катапульты и баллисты для
/// обстрела ворот и стен лагерей и городов; орудия требуют расчёта, ремонта и боеприпасов.
/// Упрощённо:
/// — SiegeEngines.Build(type): построить орудие (тратит ресурсы: дерево/металл);
/// — счётчики: Built, byType.
/// </summary>
public static class SiegeEngines
{
    public enum EngineType { Catapult, Ballista }

    private static int _catapults;
    private static int _ballistas;
    private static int _ammoUsed;

    /// <summary>Катапульт построено.</summary>
    public static int Catapults => _catapults;
    /// <summary>Баллист построено.</summary>
    public static int Ballistas => _ballistas;
    /// <summary>Боеприпасов использовано.</summary>
    public static int AmmoUsed => _ammoUsed;

    /// <summary>T-202: построить осадное орудие. Возвращает true, если построено.</summary>
    public static bool Build(EngineType type)
    {
        // Требуется дерево ×3 и металл ×1
        if (Inventory.Get("дерево") < 3) { ControlsHint.Notice("⚙️ Осада: нужно 3 дерева"); return false; }
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("⚙️ Осада: нужен металл"); return false; }

        Inventory.Remove("дерево", 3);
        Inventory.Remove("металл", 1);

        switch (type)
        {
            case EngineType.Catapult: _catapults++; ControlsHint.Notice("🪨 Катапульта построена"); break;
            case EngineType.Ballista: _ballistas++; ControlsHint.Notice("🏹 Баллиста построена"); break;
        }

        Debug.Log($"[SiegeEngines] орудие: {type}");
        return true;
    }

    /// <summary>T-202: использовать боеприпас.</summary>
    public static void UseAmmo()
    {
        _ammoUsed++;
        Debug.Log($"[SiegeEngines] боеприпас #{_ammoUsed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _catapults = 0;
        _ballistas = 0;
        _ammoUsed = 0;
    }
}