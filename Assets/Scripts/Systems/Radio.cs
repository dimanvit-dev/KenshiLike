using UnityEngine;

/// <summary>
/// T-153: Самодельное радио и перехват (S.T.A.L.K.E.R.). Из деталей собирается радио:
/// можно услышать сигналы бедствия, торговые новости и координаты. Упрощённо:
/// — Radio.Build(): собрать радио (тратит детали ×2);
/// — Radio.Listen(): слушать эфир (сигналы: бедствие/новости/координаты);
/// — счётчики: Built, MessagesHeard.
/// </summary>
public static class Radio
{
    private static bool _built;
    private static int _messagesHeard;

    /// <summary>Радио собрано?</summary>
    public static bool IsBuilt => _built;
    /// <summary>Сообщений принято.</summary>
    public static int MessagesHeard => _messagesHeard;

    /// <summary>T-153: собрать радио. Возвращает true, если успешно.</summary>
    public static bool Build()
    {
        if (_built) { ControlsHint.Notice("📻 Радио уже собрано"); return false; }
        if (Inventory.Get("деталь") < 2) { ControlsHint.Notice("📻 Радио: нужно 2 детали"); return false; }

        Inventory.Remove("деталь", 2);
        _built = true;
        ControlsHint.Notice("📻 Радио собрано!");
        Debug.Log("[Radio] радио собрано");
        return true;
    }

    /// <summary>T-153: слушать эфир. Возвращает true, если сообщение принято.</summary>
    public static bool Listen()
    {
        if (!_built) { ControlsHint.Notice("📻 Радио не собрано"); return false; }

        _messagesHeard++;
        string[] messages = { "сигнал бедствия", "торговые новости", "координаты схрона" };
        string msg = messages[Random.Range(0, messages.Length)];
        ControlsHint.Notice($"📻 Сообщением: {msg}");
        Debug.Log($"[Radio] сообщение #{_messagesHeard}: {msg}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = false;
        _messagesHeard = 0;
    }
}