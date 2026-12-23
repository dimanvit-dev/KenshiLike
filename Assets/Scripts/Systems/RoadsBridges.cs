using UnityEngine;

/// <summary>
/// T-264: Дороги и мосты (Bannerlord). Вложение ресурсов в дороги и мосты между городами
/// ускоряет караваны, снижает цены и приносит доход, но требует защиты от бандитов.
/// Упрощённо:
/// — RoadsBridges.Build(): построить дорогу/мост (тратит ресурсы);
/// — счётчики: Built, Income.
/// </summary>
public static class RoadsBridges
{
    private static int _built;
    private static int _income;
    private static int _resourcesUsed;

    /// <summary>Дорог/мостов построено.</summary>
    public static int Built => _built;
    /// <summary>Дохода получено.</summary>
    public static int Income => _income;
    /// <summary>Ресурсов использовано.</summary>
    public static int ResourcesUsed => _resourcesUsed;

    /// <summary>T-264: построить дорогу/мост. Возвращает true, если построено.</summary>
    public static bool Build()
    {
        // Требуется дерево ×2 и металл ×1
        if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🛤️ Дорога: нужно 2 дерева"); return false; }
        if (Inventory.Get("металл") < 1) { ControlsHint.Notice("🛤️ Дорога: нужен металл"); return false; }

        Inventory.Remove("дерево", 2);
        Inventory.Remove("металл", 1);
        _built++;
        _resourcesUsed += 3;
        int gold = Random.Range(5, 20);
        _income += gold;
        ControlsHint.Notice($"🛤️ Дорога построена: караваны ускоряются (+{gold} дохода)");
        Debug.Log($"[RoadsBridges] дорога #{_built}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = 0;
        _income = 0;
        _resourcesUsed = 0;
    }
}