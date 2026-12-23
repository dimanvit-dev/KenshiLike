using UnityEngine;

/// <summary>
/// T-220: Ферма животных (Kenshi/Bannerlord). Загон, корм и разведение приручённых
/// животных и птиц дают мясо, шерсть, перья и яйца, но требуют места и защиты от хищников.
/// Упрощённо:
/// — AnimalFarm.Breed(): развести животное (тратит корм);
/// — счётчики: Bred, Products.
/// </summary>
public static class AnimalFarm
{
    private static int _bred;
    private static int _products;
    private static int _feedUsed;

    /// <summary>Животных разведено.</summary>
    public static int Bred => _bred;
    /// <summary>Продукции получено.</summary>
    public static int Products => _products;
    /// <summary>Корма использовано.</summary>
    public static int FeedUsed => _feedUsed;

    /// <summary>T-220: развести животное. Возвращает true, если разведено.</summary>
    public static bool Breed()
    {
        // Требуется еда ×2 (корм)
        if (Inventory.Get("еда") < 2) { ControlsHint.Notice("🐄 Ферма: нужно 2 еды (корм)"); return false; }

        Inventory.Remove("еда", 2);
        _bred++;
        _feedUsed += 2;
        _products++;
        ControlsHint.Notice("🐄 Животное разведено: +продукция");
        Debug.Log($"[AnimalFarm] разведение #{_bred}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bred = 0;
        _products = 0;
        _feedUsed = 0;
    }
}