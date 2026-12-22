using UnityEngine;

/// <summary>
/// T-164: Долги, кредиты и ростовщики (Starsector). У ростовщика можно взять золото
/// под процент; долг растёт со временем, а коллекторы и охотники за головами приходят
/// за просрочкой. Упрощённо:
/// — Debts.Borrow(): взять кредит (золото + процент);
/// — Debts.Repay(): погасить долг (золото);
/// — счётчики: Borrowed, Repaid, CollectorsSent.
/// </summary>
public static class Debts
{
    private static int _debt;
    private static int _borrowed;
    private static int _repaid;
    private static int _collectorsSent;

    /// <summary>Текущий долг.</summary>
    public static int Debt => _debt;
    /// <summary>Взято кредитов.</summary>
    public static int Borrowed => _borrowed;
    /// <summary>Погашено.</summary>
    public static int Repaid => _repaid;
    /// <summary>Коллекторов отправлено.</summary>
    public static int CollectorsSent => _collectorsSent;

    /// <summary>T-164: взять кредит. Возвращает true, если одобрено.</summary>
    public static bool Borrow()
    {
        int amount = 100;
        int interest = 20; // 20%
        _debt += amount + interest;
        _borrowed++;
        Inventory.Add("золото", amount, false);
        ControlsHint.Notice($"💸 Кредит: +{amount} золота, долг {_debt}");
        Debug.Log($"[Debts] кредит #{_borrowed}: +{amount}, долг {_debt}");
        return true;
    }

    /// <summary>T-164: погасить долг. Возвращает true, если погашено.</summary>
    public static bool Repay()
    {
        if (_debt <= 0) { ControlsHint.Notice("💸 Долга нет"); return false; }
        if (Inventory.Get("золото") < _debt) { ControlsHint.Notice("💸 Недостаточно золота"); return false; }

        Inventory.Remove("золото", _debt);
        _repaid += _debt;
        _debt = 0;
        ControlsHint.Notice("💸 Долг погашен!");
        Debug.Log($"[Debts] долг погашен (всего {_repaid})");
        return true;
    }

    /// <summary>T-164: коллекторы (шанс 10% при просрочке).</summary>
    public static void NoteDelinquency()
    {
        if (_debt > 0 && Random.value < 0.1f)
        {
            _collectorsSent++;
            ControlsHint.Notice("👮 Коллекторы пришли за долгом!");
            Debug.Log($"[Debts] коллекторы #{_collectorsSent}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _debt = 0;
        _borrowed = 0;
        _repaid = 0;
        _collectorsSent = 0;
    }
}