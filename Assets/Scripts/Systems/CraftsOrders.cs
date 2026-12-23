using UnityEngine;

/// <summary>
/// T-266: Ремёсла и заказы горожан (Bannerlord). Кузнец, плотник, пекарь и алхимик
/// дают заказы на изготовление и поставку товаров, учат рецептам и платят репутацией.
/// Упрощённо:
/// — CraftsOrders.Accept(): принять заказ;
/// — счётчики: Accepted, Completed.
/// </summary>
public static class CraftsOrders
{
    private static int _accepted;
    private static int _completed;

    /// <summary>Заказов принято.</summary>
    public static int Accepted => _accepted;
    /// <summary>Заказов выполнено.</summary>
    public static int Completed => _completed;

    /// <summary>T-266: принять заказ горожанина.</summary>
    public static void Accept()
    {
        _accepted++;
        ControlsHint.Notice("📜 Заказ горожанин принят");
        Debug.Log($"[CraftsOrders] заказ #{_accepted}");
    }

    /// <summary>T-266: выполнить заказ.</summary>
    public static void Complete()
    {
        _completed++;
        int gold = Random.Range(15, 50);
        Inventory.Add("золото", gold, false);
        ControlsHint.Notice($"📜 Заказ выполнен: +{gold} золота");
        Debug.Log($"[CraftsOrders] выполнение #{_completed}: +{gold}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _accepted = 0;
        _completed = 0;
    }
}