using UnityEngine;

/// <summary>
/// T-296: Снегоступы и лыжи (Kenshi/Bannerlord). Из дерева, кожи и верёвок
/// делают снегоступы и лыжи: они ускоряют переход по глубокому снегу, но ломаются
/// и требуют ремонта. Упрощённо:
/// — Snowshoes.Craft(): скрафтить (тратит дерево/верёвку);
/// — счётчики: Crafted, Broken.
/// </summary>
public static class Snowshoes
{
    private static int _crafted;
    private static int _broken;

    /// <summary>Скрафчено.</summary>
    public static int Crafted => _crafted;
    /// <summary>Сломано.</summary>
    public static int Broken => _broken;

    /// <summary>T-296: скрафтить снегоступы. Возвращает true, если скрафчено.</summary>
    public static bool Craft()
    {
        // Требуется дерево ×2
        if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🎿 Снегоступы: нужно 2 дерева"); return false; }

        Inventory.Remove("дерево", 2);
        _crafted++;
        ControlsHint.Notice("🎿 Снегоступы скрафчены");
        Debug.Log($"[Snowshoes] крафт #{_crafted}");

        // Поломка: 20%
        if (Random.value < 0.2f)
        {
            _broken++;
            Debug.Log($"[Snowshoes] поломка #{_broken}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _crafted = 0;
        _broken = 0;
    }
}