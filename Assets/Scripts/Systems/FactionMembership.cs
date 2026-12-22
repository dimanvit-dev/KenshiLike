using UnityEngine;

/// <summary>
/// T-059: Вступление во фракцию (Outward). Цепочки заданий дают членство со своими
/// привилегиями. Упрощённо: автоматические цепочки по счётчикам (членство едино —
/// первая завершившаяся цепочка фиксируется):
/// — Стража: убито бандитов ≥ 5 → член городской стражи: опыт +10% (GameProgress.AddXp);
/// — Бандиты: убито бандитов ≥ 15 → путь насилия: скидка в лавках 15% (Trader.PriceOf);
/// — Отшельники: создано предметов ≥ 5 (Crafting.CraftCount) → ремесленный мир: лечение +25% (SwordCombat.Heal).
/// </summary>
public static class FactionMembership
{
    public enum Member { None, Guard, Bandits, Hermits }

    private static Member _member = Member.None;

    /// <summary>Текущее членство.</summary>
    public static Member Current => _member;

    /// <summary>Множитель опыта: Стража +10%.</summary>
    public static float XpMul => _member == Member.Guard ? 1.10f : 1f;

    /// <summary>Множитель цен лавок: Бандиты −15%.</summary>
    public static float ShopMul => _member == Member.Bandits ? 0.85f : 1f;

    /// <summary>Множитель лечения: Отшельники +25%.</summary>
    public static float HealMul => _member == Member.Hermits ? 1.25f : 1f;

    /// <summary>Вызывается каждый кадр из FactionMembershipDriver.</summary>
    public static void Tick()
    {
        if (_member != Member.None) return;

        int kills = GameProgress.BanditsKilled;
        if (kills >= 15) Join(Member.Bandits);
        else if (kills >= 5) Join(Member.Guard);
        else if (Crafting.CraftCount >= 5) Join(Member.Hermits);
    }

    private static void Join(Member m)
    {
        _member = m;
        string title = RussianName(m);
        ControlsHint.Notice($"🏛️ Вы вступили во фракцию: {title}");
        WorldEventFeed.Report($"Вступление во фракцию: {title}", 0);
        Debug.Log($"[FactionMembership] членство: {m}");
    }

    /// <summary>Русское название фракции.</summary>
    public static string RussianName(Member m)
    {
        switch (m)
        {
            case Member.Guard: return "Городская стража";
            case Member.Bandits: return "Бандитская фракция";
            case Member.Hermits: return "Отшельники";
            default: return "Без фракции";
        }
    }

    /// <summary>T-059: форсировать членство (для теста -factiontest).</summary>
    public static void ForceJoin(Member m) => Join(m);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _member = Member.None;
}

/// <summary>Драйвер членства во фракции.</summary>
public class FactionMembershipDriver : MonoBehaviour
{
    private void Update() => FactionMembership.Tick();
}