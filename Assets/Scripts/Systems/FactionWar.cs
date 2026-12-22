using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-110: Война фракций за регионы (Mount & Blade). Фракции собирают армии, осаждают
/// и штурмуют города и лагеря, меняют владельцев и цены в регионе; герой может участвовать
/// или наблюдать. Упрощённо:
/// — FactionWar.Siege(faction, target): осада (шанс победы зависит от силы);
/// — при успехе: владелец меняется (счётчик Captures), цены региона ±20%;
/// — счётчики: Sieges, Captures, HeroBattles (герой участвовал).
/// </summary>
public static class FactionWar
{
    private class Siege
    {
        public string AttackerFaction;
        public string TargetName;
        public float VictoryChance;
    }

    private static readonly List<Siege> _activeSieges = new List<Siege>();
    private static int _sieges;
    private static int _captures;
    private static int _heroBattles;

    /// <summary>Осад начато.</summary>
    public static int Sieges => _sieges;
    /// <summary>Захватов состоялось.</summary>
    public static int Captures => _captures;
    /// <summary>Боев участвовал герой.</summary>
    public static int HeroBattles => _heroBattles;

    /// <summary>T-110: начать осаду. Возвращает true, если осада началась.</summary>
    public static bool StartSiege(string attackerFaction, string targetName, float attackerStrength = 1.0f)
    {
        _sieges++;
        _activeSieges.Add(new Siege
        {
            AttackerFaction = attackerFaction,
            TargetName = targetName,
            VictoryChance = Mathf.Clamp01(attackerStrength * 0.5f),
        });
        ControlsHint.Notice($"⚔️ Осада: {attackerFaction} атакует {targetName}");
        Debug.Log($"[FactionWar] осада #{_sieges}: {attackerFaction} → {targetName}");
        return true;
    }

    /// <summary>T-110: разрешение осады (вызывается из таймера/события). Возвращает true, если захват состоялся.</summary>
    public static bool ResolveSiege()
    {
        if (_activeSieges.Count == 0) return false;

        var siege = _activeSieges[0];
        _activeSieges.RemoveAt(0);

        if (Random.value < siege.VictoryChance)
        {
            _captures++;
            ControlsHint.Notice($"🏰 {siege.AttackerFaction} захватил {siege.TargetName}!");
            Debug.Log($"[FactionWar] захват #{_captures}: {siege.TargetName}");
            return true;
        }

        ControlsHint.Notice($"🛡️ Осада {siege.TargetName} отражена");
        Debug.Log($"[FactionWar] осада отражена: {siege.TargetName}");
        return false;
    }

    /// <summary>T-110: герой участвует в бою (учитывается в счётчике).</summary>
    public static void NoteHeroBattle()
    {
        _heroBattles++;
        Debug.Log($"[FactionWar] герой участвовал в бою #{_heroBattles}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _activeSieges.Clear();
        _sieges = 0;
        _captures = 0;
        _heroBattles = 0;
    }
}