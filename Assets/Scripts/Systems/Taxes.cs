using UnityEngine;

/// <summary>
/// T-262: Налоги и пошлины (Bannerlord). С торговли в городах взимаются пошлины и налоги;
/// можно платить честно, подкупать чиновников или уклоняться, рискуя репутацией и штрафом.
/// Упрощённо:
/// — Taxes.Pay(): заплатить честно;
/// — Taxes.Bribe(): подкупить (шанс 50%);
/// — Taxes.Evade(): уклониться (штраф 30%);
/// — счётчики: Paid, Bribed, Evaded.
/// </summary>
public static class Taxes
{
    private static int _paid;
    private static int _bribed;
    private static int _evaded;
    private static int _goldPaid;

    /// <summary>Честно заплачено.</summary>
    public static int Paid => _paid;
    /// <summary>Подкупок.</summary>
    public static int Bribed => _bribed;
    /// <summary>Уклонений.</summary>
    public static int Evaded => _evaded;
    /// <summary>Золота заплачено.</summary>
    public static int GoldPaid => _goldPaid;

    /// <summary>T-262: заплатить налог честно.</summary>
    public static void Pay()
    {
        _paid++;
        int gold = 10;
        if (Inventory.Get("золото") >= gold)
        {
            Inventory.Remove("золото", gold);
            _goldPaid += gold;
        }
        Debug.Log($"[Taxes] налог #{_paid}");
    }

    /// <summary>T-262: подкупить чиновника. Возвращает true, если удалось (50%).</summary>
    public static bool Bribe()
    {
        if (Random.value < 0.5f)
        {
            _bribed++;
            ControlsHint.Notice("💰 Чиновник взят на абордаж");
            Debug.Log($"[Taxes] подкуп #{_bribed}");
            return true;
        }
        Debug.Log("[Taxes] подкуп провален");
        return false;
    }

    /// <summary>T-262: уклониться от налога.</summary>
    public static void Evade()
    {
        _evaded++;
        Debug.Log($"[Taxes] уклонение #{_evaded}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _paid = 0;
        _bribed = 0;
        _evaded = 0;
        _goldPaid = 0;
    }
}