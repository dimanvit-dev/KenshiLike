using UnityEngine;

/// <summary>
/// T-161: Аренда и покупка жилья в городе (Starsector). В городе можно снять комнату
/// или купить дом для отдыха и хранения вещей; аренда идёт по суткам, а своё жильё
/// можно обустроить и сдавать. Упрощённо:
/// — Housing.Rent(): снять комнату (тратит золото, +отдых);
/// — Housing.Buy(): купить дом (золото, хранение +сдача);
/// — счётчики: Rented, Bought.
/// </summary>
public static class Housing
{
    private static int _rented;
    private static int _bought;
    private static int _goldSpent;

    /// <summary>Комнат снято.</summary>
    public static int Rented => _rented;
    /// <summary>Домов куплено.</summary>
    public static int Bought => _bought;
    /// <summary>Золота потрачено.</summary>
    public static int GoldSpent => _goldSpent;

    /// <summary>T-161: снять комнату. Возвращает true, если хватило золота.</summary>
    public static bool Rent()
    {
        if (Inventory.Get("золото") < 20) { ControlsHint.Notice("🏠 Аренда: нужно 20 золота"); return false; }

        Inventory.Remove("золото", 20);
        _rented++;
        _goldSpent += 20;
        ControlsHint.Notice("🏠 Комната снята: отдых и хранение");
        Debug.Log($"[Housing] аренда #{_rented}: −20 золота");
        return true;
    }

    /// <summary>T-161: купить дом. Возвращает true, если хватило золота.</summary>
    public static bool Buy()
    {
        if (Inventory.Get("золото") < 200) { ControlsHint.Notice("🏠 Покупка: нужно 200 золота"); return false; }

        Inventory.Remove("золото", 200);
        _bought++;
        _goldSpent += 200;
        ControlsHint.Notice("🏠 Дом куплен: Обустройство и сдача");
        Debug.Log($"[Housing] покупка #{_bought}: −200 золота");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _rented = 0;
        _bought = 0;
        _goldSpent = 0;
    }
}