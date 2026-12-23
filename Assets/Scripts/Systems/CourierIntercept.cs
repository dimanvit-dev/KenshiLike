using UnityEngine;

/// <summary>
/// T-241: Перехват курьеров с хабаром (Kenshi/Bannerlord). Вооружённые группы перевозят
/// редкий лут между руинами и стоянками; груз можно отбить, сопроводить или выкупить
/// у курьера. Упрощённо:
/// — CourierIntercept.Raid(): перехватить курьера (шанс 60%);
/// — счётчики: Raided, Escorted, Bought.
/// </summary>
public static class CourierIntercept
{
    private static int _raided;
    private static int _escorted;
    private static int _bought;
    private static int _lootTaken;

    /// <summary>Курьеров перехвачено.</summary>
    public static int Raided => _raided;
    /// <summary>Курьеров сопровождено.</summary>
    public static int Escorted => _escorted;
    /// <summary>Курьеров выкуплено.</summary>
    public static int Bought => _bought;
    /// <summary>Лута получено.</summary>
    public static int LootTaken => _lootTaken;

    /// <summary>T-241: перехватить курьера. Возвращает true, если груз отбит (60%).</summary>
    public static bool Raid()
    {
        if (Random.value < 0.6f)
        {
            _raided++;
            int gold = Random.Range(20, 80);
            Inventory.Add("золото", gold, false);
            _lootTaken += gold;
            ControlsHint.Notice($"💰 Груз отбит: +{gold} золота");
            Debug.Log($"[CourierIntercept] перехват #{_raided}: +{gold}");
            return true;
        }

        ControlsHint.Notice("❌ Курьер ушёл");
        Debug.Log("[CourierIntercept] перехват провален");
        return false;
    }

    /// <summary>T-241: сопроводить курьера.</summary>
    public static void Escort()
    {
        _escorted++;
        Debug.Log($"[CourierIntercept] сопровождение #{_escorted}");
    }

    /// <summary>T-241: выкупить груз у курьера.</summary>
    public static void Buy()
    {
        _bought++;
        Debug.Log($"[CourierIntercept] выкуп #{_bought}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _raided = 0;
        _escorted = 0;
        _bought = 0;
        _lootTaken = 0;
    }
}