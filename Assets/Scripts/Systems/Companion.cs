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
}