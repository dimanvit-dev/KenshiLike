using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-111: Конкурирующие наёмные отряды (Mount & Blade). По миру ходят отряды
/// наёмников-соперников: они берут контракты, дерутся друг с другом и с героем;
/// бойца можно нанять или уничтожить. Упрощённо:
/// — RivalMercs.Spawn(): появляется отряд-соперник (3-5 бойцов);
/// — отряды берут контракты (счётчик Contracts), дерутся (счётчик Battles);
/// — герой может нанять (Репутация +) или уничтожить (Репутация −, лут).
/// </summary>
public static class RivalMercs
{
    public class MercenaryBand
    {
        public string Name;
        public int Size;
        public bool Hostile;  // враждебен к герою?
    }

    private static readonly List<MercenaryBand> _bands = new List<MercenaryBand>();
    private static int _contracts;
    private static int _battles;
    private static int _hired;
    private static int _destroyed;

    /// <summary>Отрядов наёмников.</summary>
    public static int BandCount => _bands.Count;
    /// <summary>Контрактов взято.</summary>
    public static int Contracts => _contracts;
    /// <summary>Боев было.</summary>
    public static int Battles => _battles;
    /// <summary>Нанято героем.</summary>
    public static int Hired => _hired;
    /// <summary>Уничтожено.</summary>
    public static int Destroyed => _destroyed;

    private static readonly string[] BandNames = { "Ржавые Волки", "Стальные Крысы", "Солёные Псы", "Пепельные Копья" };

    /// <summary>T-111: заспавнить отряд наёмников.</summary>
    public static MercenaryBand Spawn()
    {
        var band = new MercenaryBand
        {
            Name = BandNames[Random.Range(0, BandNames.Length)],
            Size = Random.Range(3, 6),
            Hostile = Random.value < 0.3f,
        };
        _bands.Add(band);
        ControlsHint.Notice($"⚔️ Отряд наёмников «{band.Name}» ({band.Size} бойцов)");
        Debug.Log($"[RivalMercs] отряд: «{band.Name}», {band.Size} бойцов");
        return band;
    }

    /// <summary>T-111: отряд взял контракт.</summary>
    public static void NoteContract()
    {
        _contracts++;
        Debug.Log($"[RivalMercs] контракт #{_contracts}");
    }

    /// <summary>T-111: бой между отрядами (или с героем).</summary>
    public static void NoteBattle(bool heroInvolved)
    {
        _battles++;
        if (heroInvolved) _hired++; // упрощённо: герой участвовал → +Hired
        Debug.Log($"[RivalMercs] бой #{_battles}, герой={(heroInvolved ? "да" : "нет")}");
    }

    /// <summary>T-111: герой уничтожил отряд.</summary>
    public static void NoteDestroyed()
    {
        _destroyed++;
        Debug.Log($"[RivalMercs] отряд уничтожен #{_destroyed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _bands.Clear();
        _contracts = 0;
        _battles = 0;
        _hired = 0;
        _destroyed = 0;
    }
}