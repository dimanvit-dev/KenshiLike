using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// B-5: ночная опасность в духе Kenshi — ночью к игроку подходят стаи волков
/// (DayNightCycle.IsNight), на рассвете они уходят. Днём ночью не спавним.
/// </summary>
public class NightWatch : MonoBehaviour
{
    private static NightWatch _instance;
    public static void Ensure()
    {
        if (_instance != null) return;
        var go = new GameObject("NightWatch");
        _instance = go.AddComponent<NightWatch>();
        DebugHooks.Ensure(); // скрытые флаги самопроверки Agent B (-loottest и др.)
    }

    private readonly List<GameObject> _nightWolves = new List<GameObject>();
    private int _spawnedTotal;

    private void Awake()
    {
        _instance = this;
        InvokeRepeating(nameof(Tick), 45f, 45f);
        InvokeRepeating(nameof(FireTick), 1f, 0.5f); // B-19: факелы и бюджет света
    }

    // B-19: ночной режим — факелы у патрульных, 2–3 охранника с факелами у каждого костра
    private bool _nightApplied;
    private readonly List<Bandit> _fireGuards = new List<Bandit>();

    /// <summary>B-19: сколько бойцов сейчас греются у костров с факелами (диагностика).</summary>
    public static int FireGuardCount => _instance != null ? _instance._fireGuards.Count : 0;

    private void FireTick()
    {
        var player = GameObject.Find("Player");
        Torch.BudgetTick(player != null ? player.transform.position : Vector3.zero); // свет — не более ~10 факелов на сцену

        bool night = DayNightCycle.IsNight;
        if (night == _nightApplied) return;
        _nightApplied = night;
        if (night) NightFalls(); else DayBreaks();
    }

    /// <summary>Ночь: патрульные зажигают факелы, у каждого костра 2–3 бойца становятся на пост.</summary>
    private void NightFalls()
    {
        foreach (var b in PatrolManager.AllMembers())
            if (b != null && !b.IsDead)
                b.SetTorch(true);

        _fireGuards.Clear();
        foreach (var camp in BanditCamp.Camps)
        {
            int want = Random.Range(2, 4); // 2–3 охранника
            int taken = 0;
            foreach (var b in Bandit.All)
            {
                if (taken >= want) break;
                if (b == null || b.IsDead || !b.Hostile || b.CurrentFaction != camp.faction) continue;
                if (b.IsBoss || b.IsRaider || b.HasForcedTarget || b.IsCompanion) continue;
                if ((b.Home - camp.center).magnitude > 16f) continue;

                // Место у костра: в стороне от наковальни и верстака (те стоят под 30° и 330°)
                float ang = (90f + taken * 90f) * Mathf.Deg2Rad;
                Vector3 spot = camp.center + new Vector3(Mathf.Cos(ang) * 2.8f, 0f, Mathf.Sin(ang) * 2.8f);
                b.SetForcedTarget(spot); // идёт к костру и стоит; врагов по-прежнему видит и бьёт
                b.SetTorch(true);
                _fireGuards.Add(b);
                taken++;
            }
        }

        int withTorch = 0;
        foreach (var b in PatrolManager.AllMembers())
            if (b != null && !b.IsDead && b.HasTorch) withTorch++;

        // B-80: городская стража несёт факелы (тот же бюджет света, что у патрульных — B-19)
        int cityWithTorch = 0;
        foreach (var watch in CityWatch._all)
        {
            if (watch == null) continue;
            foreach (var g in watch.Guards)
            {
                if (g == null || g.IsDead) continue;
                g.SetTorch(true);
                if (g.HasTorch) cityWithTorch++;
            }
        }
        Debug.Log($"[Night] факелы зажжены: патрульных с факелами {withTorch}, у костров стоят {_fireGuards.Count}, стражи городов с факелами {cityWithTorch}");
    }

    /// <summary>Рассвет: факелы гаснут (свет выключен), охрана возвращается к обычной жизни.</summary>
    private void DayBreaks()
    {
        Torch.ExtinguishAll();

        // B-80: факелы стражи городов гасятся (SetTorch(false) сбрасывает ссылку — HasTorch=false)
        foreach (var watch in CityWatch._all)
        {
            if (watch == null) continue;
            foreach (var g in watch.Guards)
                if (g != null && !g.IsDead) g.SetTorch(false);
        }

        foreach (var b in _fireGuards)
            if (b != null && !b.IsDead)
                b.SetForcedTarget(null);
        _fireGuards.Clear();
        Debug.Log("[Night] рассвет: факелы погашены, охрана у костров разошлась");
    }

    private void Tick()
    {
        if (ControlsHint.IsGameOver) return;

        // Аудит B-4: чистка списка от уничтоженных/мёртвых волков
        _nightWolves.RemoveAll(go => go == null);
        for (int i = _nightWolves.Count - 1; i >= 0; i--)
        {
            var w = _nightWolves[i].GetComponent<Wolf>();
            if (w != null && w.IsDead) _nightWolves.RemoveAt(i);
        }

        if (!DayNightCycle.IsNight)
        {
            // Рассвет: ночные волки уходят
            if (_nightWolves.Count > 0)
            {
                foreach (var go in _nightWolves)
                    if (go != null) Destroy(go);
                _nightWolves.Clear();
            }
            return;
        }

        var player = GameObject.Find("Player");
        var wg = FindObjectOfType<WorldGenerator>();
        if (player == null || wg == null) return;

        // M28: в Долине новичка ночные стаи не появляются
        Vector3 pp = player.transform.position;
        if (BiomeMap.InStarterValley(pp.x, pp.z, 10f)) return;

        // B-81: герой внутри города или в 30 м от караванной стоянки — ночные волки не спавнятся
        // (уже существующие волки дожидаются рассвета как раньше)
        if (Cities.InAny(pp.x, pp.z, 5f)) return;
        if (NearCaravanStop(pp, 30f)) return;

        int live = 0;
        foreach (var go in _nightWolves) if (go != null) live++;
        if (live >= 5) return;   // M43: ночных волков меньше (было до 8)

        for (int i = 0; i < 1; i++)   // M43: по одному волку за тик
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(40f, 70f);
            float x = player.transform.position.x + Mathf.Cos(ang) * dist;
            float z = player.transform.position.z + Mathf.Sin(ang) * dist;
            if (wg.GetSlope(x, z, 1f) > 0.9f) continue;
            if (BiomeMap.InStarterValley(x, z, 10f)) continue; // M28: в долине волков нет
            // B-81: точки спавна не ближе 35 м к городу и 25 м к лагерю бандитов
            if (Cities.InAny(x, z, 35f)) continue;
            if (NearCampFlat(x, z, 25f)) continue;

            var go = new GameObject("NightWolf");
            go.transform.position = new Vector3(x, wg.GetHeight(x, z), z);
            go.AddComponent<Wolf>();
            _nightWolves.Add(go);
            _spawnedTotal++;
        }
        if (_spawnedTotal % 6 == 0)
            Debug.Log($"[Night] ночных волков подходит: {_spawnedTotal} всего");
    }

    /// <summary>B-81: принудительный тик спавна для самопроверки (-nightwolfsafetest).</summary>
    public static void DebugForceTick() { if (_instance != null) _instance.Tick(); }

    /// <summary>B-81: сколько ночных волков заспавнено сейчас (диагностика -nightwolfsafetest).</summary>
    public static int NightWolfCount => _instance != null ? _instance._nightWolves.Count : 0;

    /// <summary>B-81: точка в радиусе караванной стоянки (горизонтально)? POI Kind=CaravanStop.</summary>
    private static bool NearCaravanStop(Vector3 pos, float radius)
    {
        foreach (var info in Poi.PoiManager.All)
        {
            if (info.Kind != Poi.PoiKind.CaravanStop) continue;
            float dx = pos.x - info.Pos.x, dz = pos.z - info.Pos.z;
            if (dx * dx + dz * dz <= radius * radius) return true;
        }
        return false;
    }

    /// <summary>B-81: точка ближе radius м (горизонтально) к какому-либо лагерю бандитов?</summary>
    private static bool NearCampFlat(float x, float z, float radius)
    {
        foreach (var camp in BanditCamp.Camps)
        {
            float dx = x - camp.center.x, dz = z - camp.center.z;
            if (dx * dx + dz * dz <= radius * radius) return true;
        }
        return false;
    }
}