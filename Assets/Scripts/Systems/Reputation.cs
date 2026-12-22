using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Фракционная репутация в духе Kenshi (Agent B):
///  - убийство бандита фракции F: репутация с F падает, с другими растёт;
///  - убийство нейтрала (охрана торговца): большой удар по репутации Нейтралов;
///  - выполнение квестов: +Нейтралы.
/// Влияние: цены торговцев (множитель 0.7..1.3) и враждебность охраны при
/// репутации Нейтралов <= NeutralHostileThreshold.
/// </summary>
public static class Reputation
{
    private static readonly Dictionary<Faction, int> _rep = new Dictionary<Faction, int>();
    private const int Min = -100, Max = 100;
    private static float _lastNeutralKillNotice; // B-88: кулдаун уведомления 5 с

    /// <summary>При этой репутации Нейтралов охрана торговцев становится враждебной.</summary>
    public const int NeutralHostileThreshold = -25;

    static Reputation()
    {
        foreach (Faction f in Enum.GetValues(typeof(Faction)))
            _rep[f] = 0;
    }

    public static int Get(Faction f)
    {
        int v;
        _rep.TryGetValue(f, out v);
        return v;
    }

    public static void Add(Faction f, int delta)
    {
        if (!_rep.ContainsKey(f)) _rep[f] = 0;
        int before = _rep[f];
        _rep[f] = Mathf.Clamp(_rep[f] + delta, Min, Max);
        // T-009: крупные изменения репутации — в журнал отношений
        if (delta != 0 && _rep[f] != before && Mathf.Abs(_rep[f] - before) >= 2)
            FactionJournal.Log($"{Factions.Russian(f)}: репутация {before} -> {_rep[f]}");
    }

    /// <summary>Убит бандит: своя фракция −3, остальные +1 (закон пустоши).
    /// B-88: убийство нейтрала (Faction.Neutral) — −2 репутации Нейтралов (уведомление с
    /// кулдауном 5 с); прочие невраждебные фракции — как в M2-5 (−10).</summary>
    public static void OnBanditKilled(Faction f, bool neutralVictim)
    {
        if (neutralVictim)
        {
            if (f == Faction.Neutral)
            {
                // B-88: убийство нейтрала — преступление: −2, уведомление (кулдаун 5 с), лог
                int before = Get(Faction.Neutral);
                Add(Faction.Neutral, -2);
                BountyTracker.NoteCrime(); // T-088: растущая награда за голову
                if (Time.time - _lastNeutralKillNotice >= 5f)
                {
                    _lastNeutralKillNotice = Time.time;
                    ControlsHint.Notice("Убийство нейтрала: репутация Нейтралов −2");
                }
                Debug.Log($"[Rep] убийство нейтрала: репутация Нейтралов {before}->{Get(Faction.Neutral)}");
                return;
            }
            Add(Faction.Neutral, -10);
            ControlsHint.Notice("Репутация Нейтралов: " + Get(Faction.Neutral));
            return;
        }
        foreach (Faction other in Enum.GetValues(typeof(Faction)))
        {
            if (other == f) Add(other, -3);
            else if (other != Faction.Neutral) Add(other, 1);
        }
    }

    /// <summary>Множитель цен для фракции: +60 репы → 0.7 (скидка), −60 → 1.3 (наценка).</summary>
    public static float PriceMultiplier(Faction f)
    {
        return Mathf.Clamp(1f - Get(f) / 200f, 0.7f, 1.3f);
    }

    /// <summary>Охрана торговцев враждебна?</summary>
    public static bool GuardsHostile => Get(Faction.Neutral) <= NeutralHostileThreshold;

    /// <summary>B-11: фракция враждебна игроку? (репутация ≤ −25 для этой фракции).</summary>
    public static bool IsHostile(Faction f)
    {
        if (f == Faction.Neutral) return GuardsHostile;
        return Get(f) <= NeutralHostileThreshold;
    }

    /// <summary>Сохранение/загрузка: пары фракция-репутация.</summary>
    public static List<SaveEntry> ToSave()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _rep)
            list.Add(new SaveEntry { key = kv.Key.ToString(), value = kv.Value });
        return list;
    }

    public static void Load(List<SaveEntry> entries)
    {
        if (entries == null) return;
        foreach (var e in entries)
        {
            Faction f;
            if (Enum.TryParse(e.key, out f)) _rep[f] = Mathf.Clamp(e.value, Min, Max);
        }
    }
}
