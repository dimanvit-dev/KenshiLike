using UnityEngine;

/// <summary>
/// T-261: Картография и продажа карт (Kenshi/Bannerlord). Разведанные места, безопасные
/// маршруты и тайники наносятся на карты, которые можно продавать торговцам, караванам
/// и искателям приключений. Упрощённо:
/// — Cartography.Draw(): начертить карту;
/// — счётчики: Drawn, Sold.
/// </summary>
public static class Cartography
{
    private static int _drawn;
    private static int _sold;

    /// <summary>Карт начерчено.</summary>
    public static int Drawn => _drawn;
    /// <summary>Карт продано.</summary>
    public static int Sold => _sold;

    /// <summary>T-261: начертить карту.</summary>
    public static void Draw()
    {
        _drawn++;
        ControlsHint.Notice("🗺️ Карта начерчена");
        Debug.Log($"[Cartography] карта #{_drawn}");
    }

    /// <summary>T-261: продать карту.</summary>
    public static void Sell()
    {
        _sold++;
        int gold = Random.Range(10, 40);
        Inventory.Add("золото", gold, false);
        ControlsHint.Notice($"🗺️ Карта продана: +{gold} золота");
        Debug.Log($"[Cartography] продажа #{_sold}: +{gold}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _drawn = 0;
        _sold = 0;
    }
}