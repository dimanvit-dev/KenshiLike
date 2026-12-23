using UnityEngine;

/// <summary>
/// T-287: Газетные вырезки и слухи (Kenshi/Bannerlord). В городах продаются газеты
/// и слухи о преступниках, сокровищах и событиях; информацию можно покупать, продавать
/// или использовать для наводки. Упрощённо:
/// — Newspapers.Buy(): купить газету/слух;
/// — счётчики: Bought, Sold.
/// </summary>
public static class Newspapers
{
    private static int _bought;
    private static int _sold;

    /// <summary>Газет/слухов куплено.</summary>
    public static int Bought => _bought;
    /// <summary>Газет/слухов продано.</summary>
    public static int Sold => _sold;

    /// <summary>T-287: купить газету/слух.</summary>
    public static void Buy()
    {
        _bought++;
        int gold = 5;
        if (Inventory.Get("золото") >= gold) Inventory.Remove("золото", gold);
        Debug.Log($"[Newspapers] покупка #{_bought}");
    }

    /// <summary>T-287: продать газету/слух.</summary>
    public static void Sell()
    {
        _sold++;
        int gold = Random.Range(3, 15);
        Inventory.Add("золото", gold, false);
        Debug.Log($"[Newspapers] продажа #{_sold}: +{gold}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bought = 0;
        _sold = 0;
    }
}