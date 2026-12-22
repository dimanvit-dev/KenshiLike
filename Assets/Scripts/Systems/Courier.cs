using UnityEngine;

/// <summary>
/// T-158: Курьерские доставки и письма (Mount & Blade). Горожане и торговцы дают срочные
/// поручения на доставку писем и посылок в другие поселения. Упрощённо:
/// — Courier.Accept(): принять поручение (требует время);
/// — Courier.Deliver(): доставить (награда: золото + репутация);
/// — счётчики: Accepted, Delivered, Failed.
/// </summary>
public static class Courier
{
    private static int _accepted;
    private static int _delivered;
    private static int _failed;

    /// <summary>Поручений принято.</summary>
    public static int Accepted => _accepted;
    /// <summary>Доставлено.</summary>
    public static int Delivered => _delivered;
    /// <summary>Провалено.</summary>
    public static int Failed => _failed;

    /// <summary>T-158: принять поручение. Возвращает true, если принято.</summary>
    public static bool Accept()
    {
        _accepted++;
        ControlsHint.Notice($"📨 Поручение принято (всего {_accepted})");
        Debug.Log($"[Courier] принято #{_accepted}");
        return true;
    }

    /// <summary>T-158: доставить. Возвращает true, если доставлено (80% успех).</summary>
    public static bool Deliver()
    {
        if (Random.value < 0.8f)
        {
            _delivered++;
            int gold = Random.Range(15, 40);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"📨 Доставлено: +{gold} золота");
            Debug.Log($"[Courier] доставлено #{_delivered}: +{gold}");
            return true;
        }

        _failed++;
        ControlsHint.Notice("📨 Поручение провалено");
        Debug.Log($"[Courier] провалено #{_failed}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _accepted = 0;
        _delivered = 0;
        _failed = 0;
    }
}