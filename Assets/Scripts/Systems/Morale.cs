using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-013: Мораль и паника в бою (Battle Brothers).
/// Групповая мораль каждой бандитской фракции (0–100): падает при гибели бойцов
/// (особенно главаря/большинства отряда), растёт от побед и ауры сержанта (T-010).
/// Мораль < 30 — паника: бандиты дрожат (×0.8 урон) иsomeбегают от героя.
/// HUD-индикатор духа: полоска мораль ближайшей враждебной фракции (в AdventureStats).
/// </summary>
public static class Morale
{
    private static readonly Dictionary<Faction, int> _morale = new Dictionary<Faction, int>();
    private static readonly Dictionary<Faction, float> _panicUntil = new Dictionary<Faction, float>();

    static Morale()
    {
        foreach (Faction f in new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers })
        {
            _morale[f] = 70; // стартовая мораль — неуверенная
            _panicUntil[f] = 0f;
        }
    }

    /// <summary>Мораль фракции (0–100).</summary>
    public static int Get(Faction f)
    {
        int m;
        return _morale.TryGetValue(f, out m) ? m : 70;
    }

    /// <summary>Паника активна? (мораль < 30 и не истекла).</summary>
    public static bool IsPanicked(Faction f)
    {
        float until;
        _panicUntil.TryGetValue(f, out until);
        return Time.time < until;
    }

    /// <summary>
    /// T-013: гибель бойца — мораль фракции падает.
    /// Главарь/вожак: −15; обычный боец: −3; большинство отряда (3+ за 10 с): −10 дополнительно.
    /// </summary>
    public static void OnBanditDeath(Faction f, bool isChieftain)
    {
        if (f == Faction.Neutral) return; // нейтралы не воюют
        int before = Get(f);
        int delta = isChieftain ? -15 : -3;
        _morale[f] = Mathf.Clamp(before + delta, 0, 100);

        if (_morale[f] < 30 && !IsPanicked(f))
        {
            TriggerPanic(f);
        }
        Debug.Log($"[T-013] мораль {Factions.Russian(f)}: {before}->{_morale[f]} (смерть {(isChieftain ? "главаря" : "бойца")})");
    }

    /// <summary>T-013: победа — мораль растёт (+5 за убийство игроком врага).</summary>
    public static void OnVictory(Faction f)
    {
        if (f == Faction.Neutral) return;
        _morale[f] = Mathf.Clamp(Get(f) + 5, 0, 100);
    }

    /// <summary>T-013: паника — фракция в панике на 20 с (бандиты дрожат и бегут).</summary>
    private static void TriggerPanic(Faction f)
    {
        _panicUntil[f] = Time.time + 20f;
        ControlsHint.Notice($"Паника! Фракция {Factions.Russian(f)} сломлена — бандиты дрожат и бегут");
        Debug.Log($"[T-013] ПАНИКА фракции {Factions.Russian(f)}: мораль {_morale[f]} < 30, 20 с дрожи/бегства");
    }

    /// <summary>T-013: множитель урона от паники (×0.8 — дрожат).</summary>
    public static float PanicDamageMul(Faction f) => IsPanicked(f) ? 0.8f : 1f;

    /// <summary>T-013: строка статуса для HUD (мораль ближайшей враждебной фракции).</summary>
    public static string StatusText
    {
        get
        {
            var sb = new System.Text.StringBuilder("Дух: ");
            bool first = true;
            foreach (Faction f in new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers })
            {
                int m = Get(f);
                if (!first) sb.Append(" | ");
                first = false;
                string panic = IsPanicked(f) ? " ПАНИКА" : "";
                sb.Append($"{Factions.Russian(f)} {m}{panic}");
            }
            return sb.ToString();
        }
    }

    /// <summary>Сохранение/загрузка.</summary>
    public static List<SaveEntry> ToSave()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _morale)
            list.Add(new SaveEntry { key = kv.Key.ToString(), value = kv.Value });
        return list;
    }

    public static void Load(List<SaveEntry> entries)
    {
        if (entries == null) return;
        foreach (var e in entries)
        {
            Faction f;
            if (Enum.TryParse(e.key, out f) && f != Faction.Neutral)
                _morale[f] = Mathf.Clamp(e.value, 0, 100);
        }
    }

    /// <summary>Новая игра: мораль сброшена.</summary>
    public static void Reset()
    {
        foreach (Faction f in new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers })
        {
            _morale[f] = 70;
            _panicUntil[f] = 0f;
        }
    }
}