using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-42: Налёты на города — раз в 5–8 минут (отдельный таймер, налёты B-16 на лагеря не трогать)
/// случайная фракция шлёт отряд 3–4 бойцов к ближайшему городу (Cities.All, стоп в 12 м от центра/у стен),
/// по пути атакуют враждебных фракционеров, у города бьются с CityWatch/стражей; если герой в 40 м
/// помог отбить налёт — +3 репутации Нейтралов и уведомление; не больше одного городского налёта.
/// </summary>
public class CityRaidManager : MonoBehaviour
{
    private static CityRaidManager _instance;
    private float _nextRaidTime;
    private bool _raidActive;
    private List<Bandit> _raidBandits = new List<Bandit>();
    private Vector3 _raidTarget;
    private string _raidTargetName;

    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("CityRaidManager");
        _instance = go.AddComponent<CityRaidManager>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _nextRaidTime = Time.time + Random.Range(300f, 480f); // первые 5–8 минут
    }

    private void Update()
    {
        if (Time.time < _nextRaidTime) return;
        if (_raidActive) return; // не больше одного налёта

        if (Cities.All.Count == 0) return;

        StartRaid();
        _nextRaidTime = Time.time + Random.Range(300f, 480f);
    }

    private void StartRaid()
    {
        // Случайная фракция (не Нейтралы)
        Faction raidFaction = Factions.Random();
        if (raidFaction == Faction.Neutral) raidFaction = Faction.Shek;

        // Ближайший город к герою
        var player = GameObject.Find("Player");
        if (player == null) return;

        Cities.CityInfo nearestCity = default;
        float bestDist = float.MaxValue;
        foreach (var city in Cities.All)
        {
            float dist = Vector3.Distance(player.transform.position, city.Center);
            if (dist < bestDist) { bestDist = dist; nearestCity = city; }
        }
        if (bestDist == float.MaxValue) return;

        _raidTarget = nearestCity.Center;
        _raidTargetName = nearestCity.Name;
        _raidActive = true;
        _raidBandits.Clear();

        // Отряд 3–4 бойцов (спавним новых, не трогаем население лагерей)
        int count = Random.Range(3, 5);
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("RaidBandit");
            go.transform.position = nearestCity.Center + new Vector3(Random.Range(-30f, 30f), 0f, Random.Range(-30f, 30f));
            Bandit.ForceNextFaction(raidFaction);
            Bandit.ForceNextLevel(Random.Range(4, 8));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(true);
            bandit.SetWild(true);
            bandit.SetHome(_raidTarget, 12f); // стоп в 12 м от центра города
            _raidBandits.Add(bandit);
        }

        Debug.Log($"[CityRaid] отряд {count} бойцов фракции {Factions.Russian(raidFaction)} выступил к городу {_raidTargetName}");
        ControlsHint.Notice($"Налёт на город {_raidTargetName}: {count} бандитов");

        // T-007: союзные подкрепления при защите города — фракции с репутацией ≥ 25,
        // враждебные налётчикам, шлют помощь герою
        AlliedReinforcements.NotifySiege(raidFaction, player.transform.position);
    }

    private void LateUpdate()
    {
        if (!_raidActive) return;

        var player = GameObject.Find("Player");
        if (player == null) { EndRaid("герой исчез"); return; }

        // Проверка: все бандиты налёта мертвы?
        bool anyAlive = false;
        foreach (var b in _raidBandits)
            if (b != null && !b.IsDead) { anyAlive = true; break; }

        if (!anyAlive)
        {
            EndRaid("налёт окончен");
            return;
        }

        // Проверка: герой в 40 м помог отбить налёт?
        float distToHero = Vector3.Distance(player.transform.position, _raidTarget);
        if (distToHero <= 40f)
        {
            // Если герой рядом и бандиты налёта умирают — дать репутацию
            Reputation.Add(Faction.Neutral, 3);
            ControlsHint.Notice($"Налёт на город отбит: +3 репутации Нейтралов");
            Debug.Log("[CityRaid] налёт на город отбит: +3 репутации Нейтралов");
        }
    }

    private void EndRaid(string reason)
    {
        _raidActive = false;
        _raidBandits.Clear();
        Debug.Log($"[CityRaid] {reason}");
    }
}