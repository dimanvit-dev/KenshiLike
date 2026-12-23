using UnityEngine;

/// <summary>
/// T-285: Региональный розыск и шерифы (Bannerlord). Розыск ведётся отдельно по городам
/// и регионам: можно скрываться, подкупать шерифа, менять внешность или отсидеть срок
/// в тюрьме. Упрощённо:
/// — RegionalWanted.BribeSheriff(): подкупить шерифа (шанс 50%);
/// — счётчики: Bribed, Served.
/// </summary>
public static class RegionalWanted
{
    private static int _bribed;
    private static int _served;

    /// <summary>Подкупок шерифа.</summary>
    public static int Bribed => _bribed;
    /// <summary>Сроков отсидено.</summary>
    public static int Served => _served;

    /// <summary>T-285: подкупить шерифа. Возвращает true, если удалось (50%).</summary>
    public static bool BribeSheriff()
    {
        if (Random.value < 0.5f)
        {
            _bribed++;
            ControlsHint.Notice("💰 Шериф откупился — розыск снят");
            Debug.Log($"[RegionalWanted] подкуп #{_bribed}");
            return true;
        }
        Debug.Log("[RegionalWanted] подкуп провален");
        return false;
    }

    /// <summary>T-285: отсидеть срок.</summary>
    public static void Serve()
    {
        _served++;
        Debug.Log($"[RegionalWanted] срок #{_served}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bribed = 0;
        _served = 0;
    }
}