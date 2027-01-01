using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// N-2: патрули фракций — у каждого лагеря 2-3 бойца обходят кольцо 20-60 м
/// вокруг своего лагеря, атакуют чужих фракционеров и игрока и возвращаются домой.
/// Ночью патруль на одного бойца больше (N-5). Мёртвых пополняет.
/// B-24: при репутации фракции ≥ +25 её патрульные помогают герою в бою.
/// </summary>
public class PatrolManager : MonoBehaviour
{
    private static PatrolManager _instance;
    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("PatrolManager");
        _instance = go.AddComponent<PatrolManager>();
    }

    private class Patrol
    {
        public Vector3 center;
        public Faction faction;
        public readonly List<Bandit> members = new List<Bandit>();
    }

    private readonly List<Patrol> _patrols = new List<Patrol>();
    private float _timer;
    private int _logged;
    private float _allyNoticeCooldown; // B-24: кулдаун уведомления 30 с

    /// <summary>Поставить лагерь под патруль (вызывается BanditCamp.Build).</summary>
    public static void AddCamp(Vector3 center, Faction faction)
    {
        Ensure();
        if (_instance == null) return;
        _instance._patrols.Add(new Patrol { center = center, faction = faction });
    }

    /// <summary>B-16: ближайший живой патруль чужой фракции — цель налёта, если враждебных лагерей нет.
    /// B-56: additionally outputs the patrol's faction (for raid-help reputation).</summary>
    public static bool TryGetHostilePatrol(Vector3 from, Faction exclude, out Vector3 center, out Faction faction)
    {
        center = Vector3.zero;
        faction = exclude;
        if (_instance == null) return false;

        float best = float.MaxValue;
        bool found = false;
        foreach (var p in _instance._patrols)
        {
            if (p.faction == exclude) continue;
            p.members.RemoveAll(m => m == null || m.IsDead);
            if (p.members.Count == 0) continue;

            Vector3 sum = Vector3.zero;
            foreach (var m in p.members) sum += m.transform.position;
            Vector3 c = sum / p.members.Count;

            float d = new Vector2(c.x - from.x, c.z - from.z).magnitude;
            if (d < best) { best = d; center = c; faction = p.faction; found = true; }
        }
        return found;
    }

    private void Update()
    {
        _timer -= Time.deltaTime;
        if (_timer > 0f) return;
        _timer = 2f;

        if (_logged < _patrols.Count && _patrols.Count > 0)
        {
            _logged = _patrols.Count;
            Debug.Log($"[Patrol] лагерей под патрулём: {_patrols.Count}");
        }

        foreach (var p in _patrols)
        {
            p.members.RemoveAll(m => m == null || m.IsDead);
            int want = DayNightCycle.IsNight ? 2 : 1;   // M43: патрули лагерей реже (было 4/3)
            while (p.members.Count < want)
            {
                var b = SpawnMember(p);
                if (b == null) break; // мир ещё не готов — попробуем в следующий тик
                p.members.Add(b);
            }
        }

        // B-24: союзные патрули помогают герою в бою
        if (_allyNoticeCooldown > 0f) _allyNoticeCooldown -= 2f;
        AllyAidHero();
    }

    /// <summary>
    /// B-24: при репутации фракции ≥ +25 её патрульные в 25 м от героя атакуют врага героя
    /// (бандит/волк/робот другой фракции), пока враг не погибнет или не уйдёт дальше 30 м.
    /// </summary>
    private void AllyAidHero()
    {
        var player = GameObject.Find("Player");
        if (player == null || MainMenu.IsOpen || ControlsHint.IsGameOver) return;
        Vector3 ppos = player.transform.position;

        foreach (var p in _patrols)
        {
            int rep = Reputation.Get(p.faction);
            if (rep < 25) continue; // фракция не союзная

            foreach (var m in p.members)
            {
                if (m == null || m.IsDead) continue;
                if (Vector3.Distance(m.transform.position, ppos) > 25f) continue;

                // Ищем врага героя рядом: бандит другой фракции, волк или робот
                Bandit enemy = FindHeroEnemy(m, p.faction, ppos);
                if (enemy != null)
                {
                    // Патрульный переключает цель на врага героя
                    m.SetForcedTarget(enemy.transform.position);
                    if (_allyNoticeCooldown <= 0f)
                    {
                        _allyNoticeCooldown = 30f;
                        Debug.Log($"[Ally] патруль фракции {Factions.Russian(p.faction)} вступил в бой за героя (репутация +{rep})");
                        ControlsHint.Notice($"Патруль фракции {Factions.Russian(p.faction)} пришёл на помощь");
                    }
                }
            }
        }
    }

    /// <summary>
    /// B-24: найти врага героя рядом (≤ 25 м от героя): бандит другой фракции, волк или робот.
    /// B-31: только враждебные герою (Hostile) и не спутники.
    /// </summary>
    private Bandit FindHeroEnemy(Bandit ally, Faction allyFaction, Vector3 heroPos)
    {
        // Бандиты другой фракции, враждебные и не спутники
        foreach (var b in Bandit.All)
        {
            if (b == null || b.IsDead) continue;
            if (b.CurrentFaction == allyFaction) continue; // свой — не враг
            if (!b.Hostile) continue; // B-31: не враждебный — не враг
            if (b.IsCompanion) continue; // B-31: спутник — не враг
            if (Vector3.Distance(b.transform.position, heroPos) > 25f) continue;
            return b;
        }

        // Волки и роботы — ищем через FindObjectsOfType (но только если есть герой в бою)
        // TODO: если нужно, добавить проверку SwordCombat/Health героя
        return null;
    }

    private Bandit SpawnMember(Patrol p)
    {
        var wg = FindObjectOfType<WorldGenerator>();
        if (wg == null) return null;

        float x = p.center.x + Random.Range(-40f, 40f);
        float z = p.center.z + Random.Range(-40f, 40f);

        var go = new GameObject("Patrol");
        go.transform.position = new Vector3(x, wg.GetHeight(x, z), z);
        go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
        Bandit.ForceNextFaction(p.faction);
        if (BanditCamp.IsDemoralizedAt(p.center))
            Bandit.ForceNextDemoralized(); // B-20: патруль сломленного лагеря пополняется слабыми новичками
        var bandit = go.AddComponent<Bandit>();
        bandit.SetPatrol(p.center, 20f, 60f);

        // B-8: 25% патрульных — лучники
        if (Random.value < 0.25f)
            bandit.SetArcher(true);

        if (DayNightCycle.IsNight)
            bandit.SetTorch(true); // B-19: ночью патрульные с факелами

        return bandit;
    }

    /// <summary>B-19: все бойцы патрулей (факелы ночью развешивает NightWatch).</summary>
    public static List<Bandit> AllMembers()
    {
        var list = new List<Bandit>();
        if (_instance == null) return list;
        foreach (var p in _instance._patrols) list.AddRange(p.members);
        return list;
    }
}