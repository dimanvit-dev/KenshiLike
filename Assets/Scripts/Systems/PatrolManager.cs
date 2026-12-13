using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// N-2: патрули фракций — у каждого лагеря 2-3 бойца обходят кольцо 20-60 м
/// вокруг своего лагеря, атакуют чужих фракционеров и игрока и возвращаются домой.
/// Ночью патруль на одного бойца больше (N-5). Мёртвых пополняет.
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

    /// <summary>Поставить лагерь под патруль (вызывается BanditCamp.Build).</summary>
    public static void AddCamp(Vector3 center, Faction faction)
    {
        Ensure();
        if (_instance == null) return;
        _instance._patrols.Add(new Patrol { center = center, faction = faction });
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
            int want = DayNightCycle.IsNight ? 4 : 3;
            while (p.members.Count < want)
            {
                var b = SpawnMember(p);
                if (b == null) break; // мир ещё не готов — попробуем в следующий тик
                p.members.Add(b);
            }
        }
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
        var bandit = go.AddComponent<Bandit>();
        bandit.SetPatrol(p.center, 20f, 60f);

        // B-8: 25% патрульных — лучники
        if (Random.value < 0.25f)
            bandit.SetArcher(true);

        return bandit;
    }
}