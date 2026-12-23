using UnityEngine;

/// <summary>
/// T-263: Оптовые склады и закупки (Bannerlord). Крупные партии товара продаются со
/// скидкой, а склад позволяет придержать товар до роста цен; нужны место и охрана запасов.
/// Упрощённо:
/// — Wholesale.Buy(): оптовая закупка (скидка 20%);
/// — счётчики: Bought, Stored.
/// </summary>
public static class Wholesale
{
    private static int _bought;
    private static int _stored;
    private static int _goldSpent;

    /// <summary>Оптовых закупок.</summary>
    public static int Bought => _bought;
    /// <summary>На складе.</summary>
    public static int Stored => _stored;
    /// <summary>Золота потрачено.</summary>
    public static int GoldSpent => _goldSpent;

    /// <summary>T-263: оптовая закупка. Возвращает true, если закупка прошла.</summary>
    public static bool Buy()
    {
        int gold = 50; // со скидкой 20% от 62.5
        if (Inventory.Get("золото") < gold) { ControlsHint.Notice("📦 Опт: недостаточно золота"); return false; }

        Inventory.Remove("золото", gold);
        _bought++;
        _goldSpent += gold;
        ControlsHint.Notice("📦 Оптовая закупка: скидка 20%");
        Debug.Log($"[Wholesale] закупка #{_bought}");
        return true;
    }

    /// <summary>T-263: придержать товар на складе.</summary>
    public static void Store()
    {
        _stored++;
        Debug.Log($"[Wholesale] склад #{_stored}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bought = 0;
        _stored = 0;
        _goldSpent = 0;
    }
}