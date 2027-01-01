using UnityEngine;

/// <summary>
/// T-332 (HB13): тиры маунтов и корм — T1–T4 маунты (скорость/груз/HP/выносливость),
/// расход корма и усталость, восстановление в стойле. Маунт-тиры уже есть в MountCarry (T-331);
/// MountTiers добавляет корм (hay/grain), усталость (fatigue) и восстановление в стойле (stable rest).
/// API: Feed(mountTier), Fatigue, RestInStable(), SpeedMul(tier), CarryKg(tier), StaminaMax(tier).
/// </summary>
public static class MountTiers
{
    public const int MinTier = 1;
    public const int MaxTier = 4;

    private static float _fatigue; // 0..100: усталость маунта (растёт от верховой езды, снижается отдыхом)
    private static int _fedCount;
    private static int _restedCount;

    /// <summary>Усталость маунта: 0 — свежий, 100 — выбит.</summary>
    public static float Fatigue => _fatigue;

    /// <summary>Сколько раз кормили (для самопроверки).</summary>
    public static int FedCount => _fedCount;
    /// <summary>Сколько раз маунт отдыхал в стойле (для самопроверки).</summary>
    public static int RestedCount => _restedCount;

    /// <summary>Максимальная выносливость маунта тира: T1 = 100, T4 = 160.</summary>
    public static float StaminaMax(int tier) => 100f + 20f * (Mathf.Clamp(tier, MinTier, MaxTier) - 1);

    /// <summary>Множитель скорости от тира: T1 = 1.0, T4 = 1.3 (базовый +0.25 от MountCarry).</summary>
    public static float SpeedMul(int tier) => 1f + 0.10f * (Mathf.Clamp(tier, MinTier, MaxTier) - 1);

    /// <summary>Груз маунта тира, кг: T1 = 8, T4 = 32 (как MountCarry.CarryBonusKg).</summary>
    public static float CarryKg(int tier) => 8f * Mathf.Clamp(tier, MinTier, MaxTier);

    /// <summary>Кормление: тратит 1 «сушёное мясо» или 1 «хлеб» → усталость -30, выносливость +20.</summary>
    public static bool Feed(int mountTier, bool silent = false)
    {
        mountTier = Mathf.Clamp(mountTier, MinTier, MaxTier);
        // Корм: сушёное мясо preferred, хлеб fallback
        string feedItem = Inventory.Get("сушёное мясо") > 0 ? "сушёное мясо" : (Inventory.Get("хлеб") > 0 ? "хлеб" : null);
        if (feedItem == null)
        {
            if (!silent) ControlsHint.Notice("Маунту нужен корм: сушёное мясо или хлеб");
            return false;
        }
        Inventory.Remove(feedItem, 1);
        _fatigue = Mathf.Max(0f, _fatigue - 30f);
        MountCarry.SetStamina(Mathf.Min(StaminaMax(mountTier), MountCarry.Stamina + 20f));
        _fedCount++;
        if (!silent) ControlsHint.Notice($"Маунт T{mountTier} накормлен ({feedItem}): усталость {Fatigue:0}, выносливость {MountCarry.Stamina:0}");
        Debug.Log($"[MountTiers] маунт T{mountTier} накормлен: {feedItem}, усталость={_fatigue:0}");
        return true;
    }

    /// <summary>Усталость от верховой езды: вызывается MountDriver при движении верхом.</summary>
    public static void TickFatigue(float dt, bool moving, int mountTier)
    {
        if (!moving) { _fatigue = Mathf.Max(0f, _fatigue - dt * 2f); return; }
        // Тяжёлый маунт и перегруз увеличивают усталость
        float load = Weight.OverEncumbered ? 1.5f : 1f;
        _fatigue = Mathf.Min(100f, _fatigue + dt * 1.5f * load * (1f + 0.1f * (Mathf.Clamp(mountTier, MinTier, MaxTier) - 1)));
    }

    /// <summary>Отдых в стойле: усталость → 0, выносливость → макс. Вызывается в городах/стойлах (T-339).</summary>
    public static void RestInStable(int mountTier, bool silent = false)
    {
        mountTier = Mathf.Clamp(mountTier, MinTier, MaxTier);
        _fatigue = 0f;
        MountCarry.SetStamina(StaminaMax(mountTier));
        _restedCount++;
        if (!silent) ControlsHint.Notice($"Маунт T{mountTier} отдохнул в стойле: усталость 0, выносливость {StaminaMax(mountTier):0}");
        Debug.Log($"[MountTiers] маунт T{mountTier} отдохнул в стойле");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fatigue = 0f;
        _fedCount = 0;
        _restedCount = 0;
    }

    /// <summary>T-340: восстановление усталости из сохранения.</summary>
    public static void RestoreFatigue(float fatigue)
    {
        _fatigue = Mathf.Clamp(fatigue, 0f, 100f);
    }
}