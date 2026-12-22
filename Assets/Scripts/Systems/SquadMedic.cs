using UnityEngine;

/// <summary>
/// T-114: Отрядный лекарь (Battle Brothers). Спутник-лекарь автоматически перевязывает
/// раны в бою и вне боя, тратит бинты и травы, ускоряет заживление и может спасти героя
/// от смерти. Упрощённо:
/// — SquadMedic.TryHeal(): попытка лечения (тратит бинт, +HP);
/// — если бинтов нет — трава (Forage); если и того нет — не лечит;
/// — счётчики: HealsDone, BandagesUsed, HerbsUsed, SavesFromDeath.
/// </summary>
public static class SquadMedic
{
    private static int _healsDone;
    private static int _bandagesUsed;
    private static int _herbsUsed;
    private static int _savesFromDeath;

    /// <summary>Лечений проведено.</summary>
    public static int HealsDone => _healsDone;
    /// <summary>Бинтов использовано.</summary>
    public static int BandagesUsed => _bandagesUsed;
    /// <summary>Трав использовано.</summary>
    public static int HerbsUsed => _herbsUsed;
    /// <summary>Спасений от смерти.</summary>
    public static int SavesFromDeath => _savesFromDeath;

    /// <summary>T-114: попытка лечения героя лекарем. Возвращает true, если вылечено.</summary>
    public static bool TryHeal()
    {
        var player = GameObject.Find("Player");
        if (player == null) return false;

        var combat = player.GetComponent<SwordCombat>();
        if (combat == null || combat.Health >= combat.MaxHealth) return false;

        // Тратим бинт, если есть; иначе траву; иначе не лечим
        string bandageItem = Healing.BandageItem;
        if (Inventory.Get(bandageItem) > 0)
        {
            Inventory.Remove(bandageItem, 1);
            _bandagesUsed++;
            combat.Heal(25f);
            _healsDone++;
            ControlsHint.Notice("🩹 Лекарь перевязал раны: +25 HP");
            Debug.Log($"[SquadMedic] лечение #{_healsDone}: бинт");
            return true;
        }

        if (Inventory.Get("лечебная трава") > 0)
        {
            Inventory.Remove("лечебная трава", 1);
            _herbsUsed++;
            combat.Heal(15f);
            _healsDone++;
            ControlsHint.Notice("🌿 Лекарь использовал траву: +15 HP");
            Debug.Log($"[SquadMedic] лечение #{_healsDone}: трава");
            return true;
        }

        Debug.Log("[SquadMedic] нечем лечить — нет бинтов и трав");
        return false;
    }

    /// <summary>T-114: лекарь спас героя от смерти (вызывается при HP ≤ 0).</summary>
    public static bool NoteSaveFromDeath()
    {
        _savesFromDeath++;
        ControlsHint.Notice("💚 Лекарь спас героя от смерти!");
        Debug.Log($"[SquadMedic] спасение от смерти #{_savesFromDeath}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _healsDone = 0;
        _bandagesUsed = 0;
        _herbsUsed = 0;
        _savesFromDeath = 0;
    }
}