using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-354 (HB17): страхование снаряжения — страховка предмета в городе за 10–25% цены,
/// выплата части стоимости после поражения, срок действия и лимит полисов.
/// API: Insure(itemName), HasInsurance, ActivePolicies(), OnDefeat() → выплата золотом,
/// EstimateValue(itemName), PremiumFor(itemName). Интегрируется в LootRisk (страховка снижает потери)
/// и Trader.OnGUI (кнопка «Застраховать снаряжение», T-355).
/// </summary>
public static class ItemInsurance
{
    public class Policy
    {
        public string itemName;
        public int value;        // оценочная стоимость предмета
        public int premium;      // уплаченная премия
        public int payout;       // выплата при поражении (50% стоимости)
        public float expiresDay; // день окончания действия
    }

    private const int MaxPolicies = 5;      // лимит одновременных полисов
    private const float PolicyDays = 3f;   // срок действия полиса (в игровых днях)

    private static readonly List<Policy> _policies = new List<Policy>();
    private static int _insuredCount;
    private static int _totalPremiumsPaid;
    private static int _totalPayoutsReceived;

    /// <summary>Сколько предметов застраховано (для самопроверки).</summary>
    public static int InsuredCount => _insuredCount;
    /// <summary>Всего уплачено премий (для самопроверки).</summary>
    public static int TotalPremiumsPaid => _totalPremiumsPaid;
    /// <summary>Всего получено выплат (для самопроверки).</summary>
    public static int TotalPayoutsReceived => _totalPayoutsReceived;
    /// <summary>Есть ли активный полис (для LootRisk — снижение потерь).</summary>
    public static bool HasInsurance => _policies.Count > 0;

    /// <summary>Оценка стоимости предмета: каталог Equipment, иначе эвристика по имени (как в Trader).</summary>
    public static int EstimateValue(string itemName)
    {
        if (string.IsNullOrEmpty(itemName) || itemName == "золото") return 0;
        foreach (var w in Equipment.WeaponCatalog)
            if (w.Name == itemName) return Mathf.RoundToInt(w.Damage * 8f);
        foreach (var a in Equipment.ArmorCatalog)
            if (a.Name == itemName) return Mathf.RoundToInt(a.Reduction * 900f) + 60;
        switch (itemName)
        {
            case "катана": return 320;
            case "латы": return 400;
            case "кольчуга": return 180;
            case "топор": return 140;
            case "копьё": return 120;
            case "посох": return 80;
            case "дубина": return 50;
            case "целебное зелье": return 60;
            default: return 30;
        }
    }

    /// <summary>Премия за страховку: 10–25% стоимости (детерминированно от стоимости, чтобы тест был устойчив).</summary>
    public static int PremiumFor(string itemName)
    {
        int value = EstimateValue(itemName);
        // 10–25%: чем дороже предмет, тем ближе к 25% (упрощённо — фикс 15% + до 10% от стоимости/100)
        float rate = Mathf.Clamp(0.15f + value / 4000f, 0.10f, 0.25f);
        return Mathf.Max(5, Mathf.RoundToInt(value * rate));
    }

    /// <summary>Застраховать предмет: проверить золото и лимит, списать премию, добавить полис.</summary>
    public static bool Insure(string itemName, bool silent = false)
    {
        if (_policies.Count >= MaxPolicies)
        {
            if (!silent) ControlsHint.Notice($"Лимит страховки: не более {MaxPolicies} полисов");
            return false;
        }
        int value = EstimateValue(itemName);
        if (value <= 0)
        {
            if (!silent) ControlsHint.Notice("Предмет не застрахован (золото/пусто)");
            return false;
        }
        int premium = PremiumFor(itemName);
        if (Inventory.Get("золото") < premium)
        {
            if (!silent) ControlsHint.Notice($"Для страховки {itemName} нужно {premium} золота");
            return false;
        }
        Inventory.Remove("золото", premium);
        _policies.Add(new Policy
        {
            itemName = itemName,
            value = value,
            premium = premium,
            payout = Mathf.RoundToInt(value * 0.5f), // выплата 50% стоимости после поражения
            expiresDay = DayNightCycle.DayCount + PolicyDays
        });
        _insuredCount++;
        _totalPremiumsPaid += premium;
        if (!silent) ControlsHint.Notice($"{itemName} застрахован за {premium} золота (выплата {value / 2} после поражения, {PolicyDays:0} дн.)");
        Debug.Log($"[ItemInsurance] {itemName} застрахован: премия {premium}, выплата {value / 2}, срок {PolicyDays:0} дн.");
        return true;
    }

    /// <summary>Активные полисы (не истекшие).</summary>
    public static List<Policy> ActivePolicies()
    {
        return _policies.FindAll(p => DayNightCycle.DayCount <= p.expiresDay);
    }

    /// <summary>Выплата после поражения: за каждый активный полис начисляется 50% стоимости предмета; истекшие полисы удаляются.</summary>
    public static int OnDefeat(bool silent = false)
    {
        int total = 0;
        var active = ActivePolicies();
        foreach (var p in active)
        {
            total += p.payout;
            _totalPayoutsReceived += p.payout;
        }
        // Удаляем истекшие полисы
        _policies.RemoveAll(p => DayNightCycle.DayCount > p.expiresDay);
        if (total > 0)
        {
            Inventory.Add("золото", total, false);
            if (!silent) ControlsHint.Notice($"Страховая выплата: +{total} золота ({active.Count} полисов)");
            Debug.Log($"[ItemInsurance] выплата после поражения: +{total} золота ({active.Count} полисов)");
        }
        return total;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _policies.Clear();
        _insuredCount = 0;
        _totalPremiumsPaid = 0;
        _totalPayoutsReceived = 0;
        Debug.Log("[ItemInsurance] сброшено при новой игре");
    }
}