using UnityEngine;

/// <summary>
/// T-203: Феоды и вассальные владения (Mount & Blade). Фракция жалует во владение
/// поселение или лагерь: налоги, гарнизон, защита и присяга, но возможны восстания
/// и претензии соседей. Упрощённо:
/// — Fiefs.Grant(fief): получить владение (налоги + гарнизон);
/// — счётчики: Granted, Taxes, Revolts.
/// </summary>
public static class Fiefs
{
    private static int _granted;
    private static int _taxes;
    private static int _revolts;
    private static int _goldIncome;

    /// <summary>Владений получено.</summary>
    public static int Granted => _granted;
    /// <summary>Налого собрано.</summary>
    public static int Taxes => _taxes;
    /// <summary>Восстаний.</summary>
    public static int Revolts => _revolts;
    /// <summary>Золота получено.</summary>
    public static int GoldIncome => _goldIncome;

    /// <summary>T-203: получить владение. Возвращает true, если получено.</summary>
    public static bool Grant(string fiefName)
    {
        _granted++;
        ControlsHint.Notice($"🏰 Владение «{fiefName}» жаловано: налоги и гарнизон");
        Debug.Log($"[Fiefs] владение #{_granted}: {fiefName}");
        return true;
    }

    /// <summary>T-203: собрать налог.</summary>
    public static void CollectTaxes()
    {
        int gold = Random.Range(15, 50);
        Inventory.Add("золото", gold, false);
        _taxes++;
        _goldIncome += gold;
        Debug.Log($"[Fiefs] налог: +{gold} золота (всего {_goldIncome})");
    }

    /// <summary>T-203: восстание (шанс 10% при наличии владений).</summary>
    public static void NoteRevolt()
    {
        if (_granted > 0 && Random.value < 0.1f)
        {
            _revolts++;
            ControlsHint.Notice("⚔️ Восстание во владении!");
            Debug.Log($"[Fiefs] восстание #{_revolts}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _granted = 0;
        _taxes = 0;
        _revolts = 0;
        _goldIncome = 0;
    }
}