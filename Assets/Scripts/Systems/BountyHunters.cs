using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-23: охотники за головами — месть фракций. Когда репутация фракции опускается
/// до ≤ −25 (Reputation.IsHostile), раз в 4–6 минут она высылает за героем отряд
/// 2–3 охотников той же фракции уровня Clamp(max(уровень героя, 5), 1, 15).
/// Охотники идут к герою (принудительная точка, как у каравана) и атакуют как
/// обычные бандиты; B-21 работает и для них (лежащего не добивают). Одновременно
/// живёт не больше одного отряда; если герой ушёл дальше 250 м и держится так
/// 120 с, отряд исчезает без награды. Лог [Bounty].
/// </summary>
public class BountyHunters : MonoBehaviour
{
    private static BountyHunters _instance;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("BountyHunters");
        _instance = go.AddComponent<BountyHunters>();
    }

    private const float RepInterval = 5f;       // проверка репутации/спавна
    private const float TrackInterval = 1f;     // ведение охотников к герою
    private const float ContactDistance = 250f; // «контакт» — герой в 250 м от охотника
    private const int SquadMin = 2, SquadMax = 3;

    /// <summary>B-23: сколько секунд отряд живёт без контакта (−bountytest укорачивает).</summary>
    public static float VanishSeconds = 120f;

    private readonly List<Bandit> _hunters = new List<Bandit>();
    private Faction _hunted = Faction.Neutral; // фракция, послед выславшая охотников
    private float _nextSpawn;
    private float _noContactT;
    private float _repT, _trackT;

    private void Update()
    {
        _trackT -= Time.deltaTime;
        if (_trackT <= 0f) { _trackT = TrackInterval; Track(); }

        _repT -= Time.deltaTime;
        if (_repT <= 0f) { _repT = RepInterval; RepTick(); }
    }

    /// <summary>Охотники идут к герою; лежащего/мёртвого героя не преследуют (B-21).</summary>
    private void Track()
    {
        if (_hunters.Count == 0) return;
        _hunters.RemoveAll(h => h == null || h.IsDead);
        if (_hunters.Count == 0) return;

        var player = GameObject.Find("Player");
        if (player == null) return;
        Vector3 ppos = player.transform.position;
        bool downed = Knockout.IsDowned || ControlsHint.IsGameOver;

        foreach (var h in _hunters)
        {
            if (h == null || h.IsDead) continue;
            h.SetForcedTarget(downed ? (Vector3?)null : ppos);
        }
    }

    private void RepTick()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) return;
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Худшая из враждебных фракций (репутация ≤ −25) мстит первой
        Faction worst = Faction.Neutral;
        int worstRep = 0;
        foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
        {
            if (f == Faction.Neutral) continue;
            if (!Reputation.IsHostile(f)) continue;
            int r = Reputation.Get(f);
            if (worst == Faction.Neutral || r < worstRep) { worst = f; worstRep = r; }
        }

        if (_hunters.Count == 0)
        {
            if (worst != Faction.Neutral && Time.time >= _nextSpawn)
                SpawnSquad(worst, worstRep, player.transform.position);
            return;
        }

        // Отряд жив: считаем время без контакта с героем
        Vector3 ppos = player.transform.position;
        bool contact = false;
        foreach (var h in _hunters)
        {
            if (h == null || h.IsDead) continue;
            if (FlatDist(h.transform.position, ppos) <= ContactDistance) { contact = true; break; }
        }

        if (contact) _noContactT = 0f;
        else
        {
            _noContactT += RepInterval;
            if (_noContactT >= VanishSeconds) Despawn("потерял след (герой >250 м дольше 120 с)");
        }
    }

    private void SpawnSquad(Faction f, int rep, Vector3 playerPos)
    {
        var wg = WorldGenerator.Instance;
        if (wg == null) return; // мир ещё не готов — попробуем в следующий тик

        int count = Random.Range(SquadMin, SquadMax + 1); // 2–3 охотника
        int level = Mathf.Clamp(Mathf.Max(GameProgress.PlayerLevel, 5), 1, 15);

        // Место спавна: 40–60 м от героя, только суша, не ближе 60 м к городам
        Vector3? spawn = null;
        for (int attempt = 0; attempt < 40 && spawn == null; attempt++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(40f, 60f);
            float x = playerPos.x + Mathf.Cos(angle) * dist;
            float z = playerPos.z + Mathf.Sin(angle) * dist;

            // M28: в Долине новичка охотники (мстят только при репутации ≤ −25) появляются за её границей
            if (BiomeMap.InStarterValley(x, z, 5f))
            {
                float d = Mathf.Sqrt(x * x + z * z);
                if (d < 0.01f) { x = 0f; z = 1f; d = 1f; }
                float outR = BiomeMap.ValleySafeRadius + 18f;
                x = x / d * outR;
                z = z / d * outR;
            }
            if (wg.WaterDepthAt(x, z) >= 0.2f) continue;   // только суша
            if (wg.GetSlope(x, z, 1f) >= 0.5f) continue;    // не слишком круто
            bool nearCity = false;
            foreach (var c in Cities.All)
                if (FlatDist(new Vector3(c.Center.x, 0f, c.Center.z), new Vector3(x, 0f, z)) < 60f)
                { nearCity = true; break; }
            if (nearCity) continue;
            spawn = new Vector3(x, wg.GetHeight(x, z), z);
        }
        if (spawn == null) return; // не нашлось подходящего места — попробуем в следующий тик

        _hunted = f;
        _hunters.Clear();
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = spawn.Value + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
            pos.y = wg.GetHeight(pos.x, pos.z);

            var go = new GameObject("BountyHunter");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * Random.Range(0.95f, 1.1f);
            Bandit.ForceNextLevel(level);
            Bandit.ForceNextFaction(f);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(true);
            _hunters.Add(bandit);
        }

        _noContactT = 0f;
        _nextSpawn = Time.time + Random.Range(240f, 360f); // следующий отряд через 4–6 минут
        Debug.Log($"[Bounty] фракция {Factions.Russian(f)}: отряд {count} охотников вышел на след (репутация −{-rep}, уровень {level})");
        ControlsHint.Notice($"Охотники за головами: фракция {Factions.Russian(f)} вышла на ваш след");
    }

    private void Despawn(string reason)
    {
        foreach (var h in _hunters)
            if (h != null) Destroy(h.gameObject);
        Debug.Log($"[Bounty] фракция {Factions.Russian(_hunted)}: отряд {reason}");
        _hunters.Clear();
    }

    private static float FlatDist(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>B-23 самопроверка (-bountytest): сводка по отряду.</summary>
    public static string SelfTest()
    {
        if (_instance == null) return "менеджер: нет";
        int alive = 0, tracking = 0;
        foreach (var h in _instance._hunters)
        {
            if (h == null || h.IsDead) continue;
            alive++;
            if (h.HasForcedTarget) tracking++;
        }
        return $"отряд={alive}, идут_к_герою={(tracking > 0 ? "да" : "нет")}";
    }
}
