using UnityEngine;

/// <summary>
/// T-163: Аукционы редких товаров (Starsector). В крупных городах периодически проходят
/// аукционы редкого оружия, брони и артефактов; ставки соперников и тайные лоты делают
/// торги азартными. Упрощённо:
/// — Auctions.Bid(): сделать ставку (золото; шанс победы 40%);
/// — выигрыш: редкий товар (кристалл/артефакт);
/// — счётчики: Bids, Won.
/// </summary>
public static class Auctions
{
    private static int _bids;
    private static int _won;

    /// <summary>Ставок сделано.</summary>
    public static int Bids => _bids;
    /// <summary>Выиграно лотов.</summary>
    public static int Won => _won;

    /// <summary>T-163: сделать ставку. Возвращает true, если лот выигран.</summary>
    public static bool Bid()
    {
        if (Inventory.Get("золото") < 50) { ControlsHint.Notice("💰 Аукцион: нужно 50 золота"); return false; }

        Inventory.Remove("золото", 50);
        _bids++;

        if (Random.value < 0.4f)
        {
            _won++;
            Inventory.Add("кристалл", 1, false);
            ControlsHint.Notice("🏆 Лот выигран: +1 кристалл!");
            Debug.Log($"[Auctions] лот выигран #{_won}");
            return true;
        }

        Debug.Log($"[Auctions] ставка проиграна #{_bids}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bids = 0;
        _won = 0;
    }
}