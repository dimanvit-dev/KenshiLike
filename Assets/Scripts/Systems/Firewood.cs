using UnityEngine;

/// <summary>
/// T-245: Заготовка дров и топливо (Kenshi). Деревья и кусты дают дрова и растопку;
/// их сушат и расходуют на костры и генератор, а сырые дрова горят хуже и дымят.
/// Упрощённо:
/// — Firewood.Chop(): заготовить дрова;
/// — счётчики: Chopped, Dried, Burned.
/// </summary>
public static class Firewood
{
    private static int _chopped;
    private static int _dried;
    private static int _burned;

    /// <summary>Дров заготовлено.</summary>
    public static int Chopped => _chopped;
    /// <summary>Дров высушено.</summary>
    public static int Dried => _dried;
    /// <summary>Дров сожжено.</summary>
    public static int Burned => _burned;

    /// <summary>T-245: заготовить дрова.</summary>
    public static void Chop()
    {
        _chopped++;
        // T-323 (HB12): топор ускоряет заготовку и даёт шанс бонусных дров; износ от работы
        if (Tools.RollBonus(Tools.Kind.Axe))
        {
            _chopped++;
            Debug.Log($"[Tools] топор T{Tools.Tier(Tools.Kind.Axe)}: бонусные дрова");
        }
        Tools.Use(Tools.Kind.Axe);
        ControlsHint.Notice("🪓 Дрова заготовлены");
        Debug.Log($"[Firewood] дрова #{_chopped}");
    }

    /// <summary>T-245: высушить дрова.</summary>
    public static void Dry()
    {
        _dried++;
        Debug.Log($"[Firewood] сушка #{_dried}");
    }

    /// <summary>T-245: сжечь дрова.</summary>
    public static void Burn()
    {
        _burned++;
        Debug.Log($"[Firewood] костёр #{_burned}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _chopped = 0;
        _dried = 0;
        _burned = 0;
    }
}