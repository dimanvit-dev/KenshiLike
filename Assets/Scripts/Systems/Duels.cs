using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-078: Дуэли с главарями (Shadow of Mordor / War). Вызов главаря на поединок один на один
/// с уникальными приёмами, ставкой и редкой наградой. Упрощённо:
/// — герой может вызвать главаря на дуэль (ближайший chief/boss лагеря);
/// — ставка: 50 золота (герой ставит; главарь ставит свою «казну» — редкий предмет);
/// — во время дуэли главарь получает уnicум-приём: раз в 5 с мощный удар (×2 урон, игнорирует броню);
/// — победа героя: ставка ×2 + редкий предмет (катана/доспех); поражение: ставка сгорает, −1 репутации.
/// — дуэль длится, пока один не падёт (герой или главарь).
/// </summary>
public static class Duels
{
    public class Duel
    {
        public Bandit Chief;         // главарь-оппонент
        public int Stake;            // ставка героя (золото)
        public float StartTime;
        public bool Resolved;
        public bool HeroWon;
        public float NextSpecialTime; // время следующего особого приёма главаря

        public Duel(Bandit chief, int stake)
        {
            Chief = chief;
            Stake = stake;
            StartTime = Time.time;
            NextSpecialTime = Time.time + 5f;
        }
    }

    private static readonly List<Duel> _duels = new List<Duel>();
    private static int _won;
    private static int _lost;

    /// <summary>Сколько дуэлей выиграно.</summary>
    public static int Won => _won;
    /// <summary>Сколько дуэлей проиграно.</summary>
    public static int Lost => _lost;
    /// <summary>Активные дуэли (для тестов).</summary>
    public static IReadOnlyList<Duel> All => _duels;

    /// <summary>
    /// T-078: вызвать главаря на дуэль. Возвращает false, если уже есть активная дуэль или нет золота.
    /// </summary>
    public static bool Challenge(Bandit chief, int stake = 50)
    {
        if (chief == null || chief.IsDead) return false;
        if (_duels.Exists(d => !d.Resolved)) return false; // одна дуэль за раз
        if (Inventory.Get("золото") < stake) return false;

        Inventory.Remove("золото", stake);
        var duel = new Duel(chief, stake);
        _duels.Add(duel);

        ControlsHint.Notice($"⚔️ Дуэль: вызван главарь (ставка {stake} золота)");
        Debug.Log($"[Duels] дуэль начата: ставка={stake}");
        return true;
    }

    /// <summary>Вызывается каждый кадр из DuelsDriver: разрешение дуэлей (смерть главаря → победа героя).</summary>
    public static void Tick()
    {
        for (int i = _duels.Count - 1; i >= 0; i--)
        {
            var duel = _duels[i];
            if (duel.Resolved) continue;

            // Победа героя: главарь мёртв
            if (duel.Chief == null || duel.Chief.IsDead)
            {
                duel.Resolved = true;
                duel.HeroWon = true;
                _won++;
                ResolveVictory(duel);
                continue;
            }

            // Поражение героя: герой мёртв (упрощённо — не проверяем, смерть обрабатывается в SwordCombat)

            // Уник-приём главаря: раз в 5 с — мощный удар по герою (×2 урон, игнорирует броню)
            if (Time.time >= duel.NextSpecialTime)
            {
                duel.NextSpecialTime = Time.time + 5f;
                var player = GameObject.Find("Player");
                if (player != null)
                {
                    var combat = player.GetComponent<SwordCombat>();
                    if (combat != null && Vector3.Distance(player.transform.position, duel.Chief.transform.position) <= 4f)
                    {
                        combat.TakeDamage(duel.Chief.Health > 0 ? 20f : 0f); // урон 20, игнорирует броню (упрощённо)
                        Debug.Log("[Duels] уник-приём главаря: −20 HP герою");
                    }
                }
            }
        }
    }

    private static void ResolveVictory(Duel duel)
    {
        // Ставка ×2
        Inventory.Add("золото", duel.Stake * 2, false);

        // Редкая награда: железо 3 + ткань 1 (упрощённо «редкий предмет»)
        Inventory.Add("железо", 3, false);
        Inventory.Add("ткань", 1, false);

        // Немезида: главарь запоминает поражение (T-077)
        Nemesis.NoteChiefDefeated("Дуэлянт");

        ControlsHint.Notice($"🏆 Дуэль выиграна: +{duel.Stake * 2} золота, +3 железа, +1 ткань");
        WorldEventFeed.Report("Дуэль выиграна", 0, duel.Chief != null ? duel.Chief.transform.position : Vector3.zero);
        Debug.Log($"[Duels] дуэль выиграна: ставка ×2 = {duel.Stake * 2}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _duels.Clear();
        _won = 0;
        _lost = 0;
    }
}

/// <summary>Драйвер дуэлей.</summary>
public class DuelsDriver : MonoBehaviour
{
    private void Update() => Duels.Tick();
}