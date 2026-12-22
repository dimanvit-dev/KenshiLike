using UnityEngine;

/// <summary>
/// T-162: Торговые пакты и монополии (Starsector). С городом можно заключить торговый
/// пакт на эксклюзивную поставку товара; монополия приносит доход, но конкуренты и
/// блокады ей угрожают. Упрощённо:
/// — TradePacts.Sign(city): пакт подписан (доход +риск блокады);
/// — доход: золото/день (счётчик);
/// — счётчики: Pacts, Income.
/// </summary>
public static class TradePacts
{
    private static int _pacts;
    private static int _income;
    private static int _blockades;

    /// <summary>Пактов подписано.</summary>
    public static int Pacts => _pacts;
    /// <summary>Дохода получено.</summary>
    public static int Income => _income;
    /// <summary>Блокад пережито.</summary>
    public static int Blockades => _blockades;

    /// <summary>T-162: подписать торговый пакт. Возвращает true, если подписан.</summary>
    public static bool Sign(string city)
    {
        _pacts++;
        ControlsHint.Notice($"📜 Пакт с «{city}»: эксклюзивная поставка");
        Debug.Log($"[TradePacts] пакт #{_pacts}: {city}");
        return true;
    }

    /// <summary>T-162: получить доход (золото).</summary>
    public static void ReceiveIncome()
    {
        int gold = Random.Range(10, 30);
        Inventory.Add("золото", gold, false);
        _income += gold;
        Debug.Log($"[TradePacts] доход: +{gold} золота (всего {_income})");
    }

    /// <summary>T-162: блокада (шанс 20% при наличии пакта).</summary>
    public static void NoteBlockade()
    {
        if (_pacts > 0 && Random.value < 0.2f)
        {
            _blockades++;
            ControlsHint.Notice("⛔ Блокада: конкуренты давят монополию!");
            Debug.Log($"[TradePacts] блокада #{_blockades}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _pacts = 0;
        _income = 0;
        _blockades = 0;
    }
}