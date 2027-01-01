using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-373 (HB21): модификаторы подземелий — случайные аффиксы забега (яд, тьма, ярость врагов,
/// богатые сокровища, ловушки), влияние на параметры/награды.
/// API: RollModifiers(tier), ActiveModifiers(), ModifierMultiplier(kind), ClearModifiers().
/// Интегрируется с DungeonRun (T-371), DungeonFloors (T-372), LootChest/RuinLoot (T-377).
/// </summary>
public static class DungeonModifiers
{
    public enum ModifierKind { Poison, Darkness, EnemyFury, RichTreasure, Traps }

    public class Modifier
    {
        public ModifierKind kind;
        public string name;
        public string description;
        public float effectMultiplier; // множитель влияния ( >1 — усиление, <1 — ослабление)
    }

    private static readonly List<Modifier> _active = new List<Modifier>();
    private static int _rollsPerformed;
    private static int _modifiersApplied;

    /// <summary>Сколько бросков модификаторов сделано (для самопроверки).&lt;/summary&gt;
    public static int RollsPerformed => _rollsPerformed;
    /// <summary>Сколько модификаторов применено (для самопроверки).&lt;/summary&gt;
    public static int ModifiersApplied => _modifiersApplied;

    /// <summary>Описание модификатора: (название, описание, множитель влияния).</summary>
    public static (string name, string description, float multiplier) ModifierInfo(ModifierKind kind)
    {
        switch (kind)
        {
            case ModifierKind.Poison: return ("Яд", "Урон ядом 1 HP/сек в подземелье", 1.5f);
            case ModifierKind.Darkness: return ("Тьма", "Видимость снижена, враги атакуют из темноты", 0.7f);
            case ModifierKind.EnemyFury: return ("Ярость врагов", "Враги наносят +50% урона, но падают быстрее", 1.5f);
            case ModifierKind.RichTreasure: return ("Богатые сокровища", "Лут в 2 раза ценнее, но врагов больше", 2.0f);
            case ModifierKind.Traps: return ("Ловушки", "Ловушки активны, урон ×2, но награда +30%", 2.0f);
            default: return ("???", "", 1.0f);
        }
    }

    /// <summary>Бросить случайные модификаторы забега: 1–3 аффикса в зависимости от тира (T1 — 1, T5 — 3).&lt;/summary&gt;
    public static void RollModifiers(int tier, bool silent = false)
    {
        ClearModifiers();
        _rollsPerformed++;

        tier = Mathf.Clamp(tier, 1, 5);
        int count = 1 + (tier - 1) / 2; // T1-T2 — 1, T3-T4 — 2, T5 — 3

        var allKinds = new List<ModifierKind>
        {
            ModifierKind.Poison, ModifierKind.Darkness, ModifierKind.EnemyFury,
            ModifierKind.RichTreasure, ModifierKind.Traps
        };

        for (int i = 0; i < count && allKinds.Count > 0; i++)
        {
            int idx = Random.Range(0, allKinds.Count);
            var kind = allKinds[idx];
            allKinds.RemoveAt(idx);

            var (name, description, multiplier) = ModifierInfo(kind);
            _active.Add(new Modifier { kind = kind, name = name, description = description, effectMultiplier = multiplier });
            _modifiersApplied++;
        }

        if (!silent)
        {
            string mods = string.Join(", ", _active.ConvertAll(m => m.name));
            ControlsHint.Notice($"Модификаторы подземелья T{tier}: {mods}");
        }
        Debug.Log($"[DungeonModifiers] брошено {_active.Count} модификаторов для T{tier}: {string.Join(", ", _active.ConvertAll(m => m.name))}");
    }

    /// <summary>Активные модификаторы забега.&lt;/summary&gt;
    public static List<Modifier> ActiveModifiers() => new List<Modifier>(_active);

    /// <summary>Множитель влияния модификатора (1.0 если модификатор неактивен).&lt;/summary&gt;
    public static float ModifierMultiplier(ModifierKind kind)
    {
        foreach (var m in _active)
            if (m.kind == kind) return m.effectMultiplier;
        return 1.0f;
    }

    /// <summary>Есть ли активный модификатор данного типа.&lt;/summary&gt;
    public static bool HasModifier(ModifierKind kind)
    {
        foreach (var m in _active)
            if (m.kind == kind) return true;
        return false;
    }

    /// <summary>Очистить модификаторы (при выходе из подземелья).&lt;/summary&gt;
    public static void ClearModifiers()
    {
        _active.Clear();
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _active.Clear();
        _rollsPerformed = 0;
        _modifiersApplied = 0;
        Debug.Log("[DungeonModifiers] сброшено при новой игре");
    }
}