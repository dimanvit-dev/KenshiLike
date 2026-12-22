using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-108: Инвестиции в караваны и мастерские (Mount & Blade). Можно вложить золото
/// в городскую мастерскую или караван и получать долю прибыли раз в сутки; наём каравана
/// защищает вложение. Упрощённо:
/// — Investments.Invest(target, amount): вложение (мин. 50 золота);
/// — Tick (раз в сутки / по таймеру): прибыль 10% от вложения, счётчики Profits;
/// — счётчики: Invested (вложений), TotalProfit.
/// </summary>
public static class Investments
{
    private class Investment
    {
        public string Target;    // имя мастерской/каравана
        public int Amount;
    }

    private static readonly List<Investment> _investments = new List<Investment>();
    private static int _invested;
    private static int _totalProfit;

    /// <summary>Вложений сделано.</summary>
    public static int Invested => _invested;
    /// <summary>Общей прибыли.</summary>
    public static int TotalProfit => _totalProfit;
    /// <summary>Активных вложений.</summary>
    public static int ActiveCount => _investments.Count;

    /// <summary>T-108: вложить золото. Возвращает true, если успешно (мин. 50).</summary>
    public static bool Invest(string target, int amount)
    {
        if (amount < 50) { ControlsHint.Notice("💰 Инвестиции: минимум 50 золота"); return false; }
        if (Inventory.Get("золото") < amount) { ControlsHint.Notice("💰 Инвестиции: не хватает золота"); return false; }

        Inventory.Remove("золото", amount);
        _investments.Add(new Investment { Target = target, Amount = amount });
        _invested++;
        ControlsHint.Notice($"💰 Инвестиция: {amount} золота в «{target}»");
        Debug.Log($"[Investments] вложение #{_invested}: {target} = {amount}");
        return true;
    }

    /// <summary>T-108: суточная прибыль — 10% от каждого вложения (вызывается из Tick раз в сутки).</summary>
    public static void DailyProfit()
    {
        foreach (var inv in _investments)
        {
            int profit = Mathf.FloorToInt(inv.Amount * 0.10f);
            if (profit <= 0) continue;
            Inventory.Add("золото", profit, false);
            _totalProfit += profit;
            Debug.Log($"[Investments] прибыль: «{inv.Target}» +{profit} (всего {_totalProfit})");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _investments.Clear();
        _invested = 0;
        _totalProfit = 0;
    }
}