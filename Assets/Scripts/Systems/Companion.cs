using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-12: Статический список наёмников-спутников игрока.
/// Спутник — нейтральный Bandit с флагом IsCompanion, который следует за игроком и бьёт его врагов.
/// </summary>
public static class Companion
{
    private static readonly List<Bandit> _companions = new List<Bandit>();

    /// <summary>Список спутников (публичное свойство для DIAG и сохранения).</summary>
    public static IReadOnlyList<Bandit> Companions => _companions;

    /// <summary>Добавить спутника (максимум 2).</summary>
    public static void Add(Bandit companion)
    {
        if (_companions.Count >= 2) return;
        if (companion == null || companion.IsDead) return;
        _companions.Add(companion);
    }

    /// <summary>Убрать спутника (при смерти или увольнении).</summary>
    public static void Remove(Bandit companion)
    {
        _companions.Remove(companion);
    }

    /// <summary>Очистить список (при загрузке сохранения, если Agent A будет сохранять спутников).</summary>
    public static void ClearCompanions()
    {
        _companions.Clear();
    }

    /// <summary>Количество живых спутников.</summary>
    public static int AliveCount
    {
        get
        {
            int count = 0;
            foreach (var c in _companions)
                if (c != null && !c.IsDead) count++;
            return count;
        }
    }

    // B-85: кулдаун спутника-лекаря (общий на всех спутников — не тратить два бинта подряд)
    private static float _nextAidT = 0f;

    /// <summary>
    /// B-85: спутник-лекарь — если герой тяжело ранен вне боя (HP &lt; 40% максимума),
    /// ближайший живой спутник в 8 м перевязывает его: 1 бинт → +40 HP, раны сняты.
    /// Условия: герой не без сознания (Knockout.IsDowned), нет враждебных врагов в 15 м,
    /// у героя есть бинты; кулдаун 8 с (общий на всех спутников). Вызывается из
    /// Bandit.UpdateCompanion — работает только при наличии спутника.
    /// </summary>
    public static void TryAidHero()
    {
        if (Time.time < _nextAidT) return;
        var player = GameObject.Find("Player");
        if (player == null) return;
        var combat = player.GetComponent<SwordCombat>();
        if (combat == null) return;
        if (Knockout.IsDowned) return;                        // герой без сознания
        if (combat.Health >= 0.4f * combat.MaxHealth) return;   // не тяжело ранен
        if (Caravan.HostileEnemyNear(player.transform.position, 15f)) return; // враги рядом
        int bandages = Inventory.Get(Healing.BandageItem);
        if (bandages <= 0) return;

        // Ближайший живой спутник в 8 м от героя
        Bandit nearest = null;
        float best = 8f;
        foreach (var c in _companions)
        {
            if (c == null || c.IsDead || !c.IsCompanion) continue;
            float d = Vector3.Distance(player.transform.position, c.transform.position);
            if (d <= best) { best = d; nearest = c; }
        }
        if (nearest == null) return;

        // Перевязка: 1 бинт → +40 HP, раны сняты
        _nextAidT = Time.time + 8f;
        Inventory.Remove(Healing.BandageItem, 1);
        float hpA = combat.Health;
        combat.Heal(40f);
        Wounds.CureAll();
        ControlsHint.Notice("Спутник перевязал вас: +40 HP (бинт −1)");
        Debug.Log($"[Companion] перевязка героя: hp {hpA:0}->{combat.Health:0}, бинтов {bandages}->{Inventory.Get(Healing.BandageItem)}");
    }
}