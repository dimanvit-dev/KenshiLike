using UnityEngine;

/// <summary>
/// T-339 (HB14): стойла и продажа маунтов — в городах/на стоянках продажа, постой, лечение и
/// кормление маунтов; цены от тира и репутации. API: BuyMount(tier), RestMount(), FeedMount(), HealMount();
/// цены: BuyPrice(tier, reputation), RestPrice(tier), FeedPrice(), HealPrice(tier).
/// Интегрируется с MountCarry/MountTiers (T-332): тир маунта, выносливость, усталость.
/// </summary>
public static class Stables
{
    private static int _boughtCount;
    private static int _restedCount;
    private static int _fedCount;
    private static int _healedCount;

    /// <summary>Маунтов куплено (для самопроверки).</summary>
    public static int BoughtCount => _boughtCount;
    /// <summary>Маунтов отдохнуло в стойле (для самопроверки).</summary>
    public static int RestedCount => _restedCount;
    /// <summary>Маунтов накормлено (для самопроверки).</summary>
    public static int FedCount => _fedCount;
    /// <summary>Маунтов вылечено (для самопроверки).</summary>
    public static int HealedCount => _healedCount;

    /// <summary>Цена покупки маунта тира: база 100 × тир, скидка от репутации Нейтралов (до -30%).</summary>
    public static int BuyPrice(int tier, int reputation)
    {
        float basePrice = 100f * Mathf.Clamp(tier, 1, 4);
        float repDiscount = Mathf.Clamp01(reputation / 100f) * 0.3f; // до -30% при 100 репутации
        return Mathf.Max(50, Mathf.RoundToInt(basePrice * (1f - repDiscount)));
    }

    /// <summary>Цена постойка (отдых в стойле): 10 золота × тир.</summary>
    public static int RestPrice(int tier) => 10 * Mathf.Clamp(tier, 1, 4);

    /// <summary>Цена кормления: 5 золота (упрощённо — фиксированная, корм можно купить отдельно).</summary>
    public static int FeedPrice() => 5;

    /// <summary>Цена лечения маунта: 20 золота × тир (восстановление выносливости/усталости).</summary>
    public static int HealPrice(int tier) => 20 * Mathf.Clamp(tier, 1, 4);

    /// <summary>Купить маунта тира: проверить золото, списать, установить тир маунта (MountCarry.SetTier), bought++.</summary>
    public static bool BuyMount(int tier, bool silent = false)
    {
        tier = Mathf.Clamp(tier, 1, 4);
        int reputation = Reputation.Get(Faction.Neutral);
        int price = BuyPrice(tier, reputation);
        if (Inventory.Get("золото") < price)
        {
            if (!silent) ControlsHint.Notice($"Для покупки маунта T{tier} нужно {price} золота (репутация {reputation} — скидка {(1f - price / (100f * tier)) * 100f:0}%)");
            return false;
        }
        Inventory.Remove("золото", price);
        MountCarry.SetTier(tier);
        MountCarry.SetHasMount(true);
        _boughtCount++;
        if (!silent) ControlsHint.Notice($"Маунт T{tier} куплен за {price} золота");
        Debug.Log($"[Stables] маунт T{tier} куплен за {price} золота (репутация {reputation})");
        return true;
    }

    /// <summary>Постой в стойле: отдохнуть (MountTiers.RestInStable), списать золото (RestPrice).</summary>
    public static bool RestMount(bool silent = false)
    {
        if (!MountCarry.HasMount)
        {
            if (!silent) ControlsHint.Notice("Сначала купите маунта");
            return false;
        }
        int tier = MountCarry.Tier;
        int price = RestPrice(tier);
        if (Inventory.Get("золото") < price)
        {
            if (!silent) ControlsHint.Notice($"Для постойка нужно {price} золота");
            return false;
        }
        Inventory.Remove("золото", price);
        MountTiers.RestInStable(tier, silent: true);
        _restedCount++;
        if (!silent) ControlsHint.Notice($"Маунт T{tier} отдохнул в стойле за {price} золота: усталость 0, выносливость макс");
        Debug.Log($"[Stables] постой: маунт T{tier} отдохнул за {price} золота");
        return true;
    }

    /// <summary>Покормить маунта: списать золото (FeedPrice), вызов MountTiers.Feed.</summary>
    public static bool FeedMount(bool silent = false)
    {
        if (!MountCarry.HasMount)
        {
            if (!silent) ControlsHint.Notice("Сначала купите маунта");
            return false;
        }
        int price = FeedPrice();
        if (Inventory.Get("золото") < price)
        {
            if (!silent) ControlsHint.Notice($"Для кормления нужно {price} золота");
            return false;
        }
        Inventory.Remove("золото", price);
        bool fed = MountTiers.Feed(MountCarry.Tier, silent: true);
        if (!fed)
        {
            // Корм не сработал (нет сушёного мяса/хлеба) — вернуть золото
            Inventory.Add("золото", price, false);
            if (!silent) ControlsHint.Notice("Нужен корм: сушёное мясо или хлеб");
            return false;
        }
        _fedCount++;
        if (!silent) ControlsHint.Notice($"Маунт накормлен за {price} золота");
        Debug.Log($"[Stables] кормление: маунт T{MountCarry.Tier} накормлен за {price} золота");
        return true;
    }

    /// <summary>Вылечить маунта: списать золото (HealPrice), восстановить выносливость/усталость (MountTiers.RestInStable).</summary>
    public static bool HealMount(bool silent = false)
    {
        if (!MountCarry.HasMount)
        {
            if (!silent) ControlsHint.Notice("Сначала купите маунта");
            return false;
        }
        int tier = MountCarry.Tier;
        int price = HealPrice(tier);
        if (Inventory.Get("золото") < price)
        {
            if (!silent) ControlsHint.Notice($"Для лечения нужно {price} золота");
            return false;
        }
        Inventory.Remove("золото", price);
        MountTiers.RestInStable(tier, silent: true); // усталость 0, выносливость макс
        _healedCount++;
        if (!silent) ControlsHint.Notice($"Маунт T{tier} вылечен за {price} золота: выносливость {MountTiers.StaminaMax(tier):0}");
        Debug.Log($"[Stables] лечение: маунт T{tier} вылечен за {price} золота");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _boughtCount = 0;
        _restedCount = 0;
        _fedCount = 0;
        _healedCount = 0;
        Debug.Log("[Stables] сброшено при новой игре");
    }
}