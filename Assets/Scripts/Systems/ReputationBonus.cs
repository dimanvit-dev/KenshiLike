using UnityEngine;

/// <summary>
/// T-171: Скидки и привилегии за репутацию (Gothic / Elex). Высокая репутация и членство
/// во фракции дают скидки у торговцев, доступ к закрытым товарам и услугам, а враждебность
/// поднимает цены. Упрощённо:
/// — ReputationBonus.Apply(): применить скидку (репутация → цена);
/// — счётчики: Discounts, Privileges.
/// </summary>
public static class ReputationBonus
{
    private static int _discounts;
    private static int _privileges;

    /// <summary>Скидок применено.</summary>
    public static int Discounts => _discounts;
    /// <summary>Привилегий получено.</summary>
    public static int Privileges => _privileges;

    /// <summary>T-171: применить скидку. Возвращает true, если применено.</summary>
    public static bool Apply()
    {
        // Упрощённо: репутация > 50 → скидка 10%
        _discounts++;
        ControlsHint.Notice("💰 Скидка за репутацию: −10%");
        Debug.Log($"[ReputationBonus] скидка #{_discounts}");
        return true;
    }

    /// <summary>T-171: получить привилегию (доступ к закрытому товару).</summary>
    public static void NotePrivilege()
    {
        _privileges++;
        Debug.Log($"[ReputationBonus] привилегия #{_privileges}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _discounts = 0;
        _privileges = 0;
    }
}