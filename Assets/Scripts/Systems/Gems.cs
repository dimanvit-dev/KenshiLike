using UnityEngine;

/// <summary>
/// T-138: Минералы и самоцветы (The Long Dark). В скалах встречаются жилы самоцветов
/// и кристаллов; их добывают киркой, гранят и продают. Упрощённо:
/// — Gems.Mine(): добыть самоцвет (шанс 30%: +1 кристалл);
/// — огранка: +стоимость (счётчик Cut);
/// — продажа: золото;
/// — счётчики: Mined, Cut, Sold.
/// </summary>
public static class Gems
{
    private static int _mined;
    private static int _cut;
    private static int _sold;

    /// <summary>Добыто.</summary>
    public static int Mined => _mined;
    /// <summary>Огранено.</summary>
    public static int Cut => _cut;
    /// <summary>Продано.</summary>
    public static int Sold => _sold;

    /// <summary>T-138: добыть самоцвет. Возвращает true, если жила найдена.</summary>
    public static bool Mine()
    {
        if (Random.value < 0.3f)
        {
            _mined++;
            Inventory.Add("кристалл", 1, false);
            ControlsHint.Notice("💎 Жила самоцветов найдена: +1 кристалл");
            Debug.Log($"[Gems] добыча #{_mined}");
            return true;
        }
        return false;
    }

    /// <summary>T-138: огранить кристалл. Возвращает true, если есть кристаллы.</summary>
    public static bool CutGem()
    {
        if (Inventory.Get("кристалл") < 1) { ControlsHint.Notice("💎 Огранка: нет кристаллов"); return false; }

        Inventory.Remove("кристалл", 1);
        _cut++;
        ControlsHint.Notice($"💎 Кристалл огранён (всего {_cut})");
        Debug.Log($"[Gems] огранка #{_cut}");
        return true;
    }

    /// <summary>T-138: продать огранённый кристалл. Возвращает true, если продано.</summary>
    public static bool Sell()
    {
        if (Inventory.Get("огранённый кристалл") < 1) return false;

        Inventory.Remove("огранённый кристалл", 1);
        int gold = Random.Range(30, 80);
        Inventory.Add("золото", gold, false);
        _sold++;
        ControlsHint.Notice($"💎 Продано: +{gold} золота");
        Debug.Log($"[Gems] продажа #{_sold}: +{gold}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _mined = 0;
        _cut = 0;
        _sold = 0;
    }
}