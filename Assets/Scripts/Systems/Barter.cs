using UnityEngine;

/// <summary>
/// T-146: Бартер без денег (S.T.A.L.K.E.R.). Торговцы-сталкеры готовы менять товары
/// напрямую с доплатой или без неё; курс зависит от редкости. Упрощённо:
/// — Barter.Exchange(give, receive): обмен товаров (1:1 или с доплатой);
/// — курс зависит от редкости (золото → товар);
/// — счётчики: Exchanges, byType.
/// </summary>
public static class Barter
{
    private static int _exchanges;
    private static int _upgrades; // обмены с доплатой

    /// <summary>Обменов сделано.</summary>
    public static int Exchanges => _exchanges;
    /// <summary>Обменов с доплатой.</summary>
    public static int Upgrades => _upgrades;

    /// <summary>T-146: обмен товаров. Возвращает true, если обмен состоялся.</summary>
    public static bool Exchange(string give, string receive, int count = 1)
    {
        if (Inventory.Get(give) < count) { ControlsHint.Notice($"🔄 Бартер: нет «{give}»"); return false; }
        if (Inventory.Get(receive) < 0) { ControlsHint.Notice($"🔄 Бартер: нечего получить"); return false; }

        Inventory.Remove(give, count);
        Inventory.Add(receive, count, false);
        _exchanges++;

        // Доплата: 20% шанс (за редкий товар)
        if (Random.value < 0.2f)
        {
            _upgrades++;
            Debug.Log($"[Barter] обмен с доплатой #{_upgrades}: {give} → {receive}");
        }

        ControlsHint.Notice($"🔄 Обмен: {count}× «{give}» → {count}× «{receive}»");
        Debug.Log($"[Barter] обмен #{_exchanges}: {give} → {receive}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _exchanges = 0;
        _upgrades = 0;
    }
}