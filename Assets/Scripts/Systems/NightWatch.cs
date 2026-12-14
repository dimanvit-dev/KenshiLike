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

        int live = 0;
        foreach (var go in _nightWolves) if (go != null) live++;
        if (live >= 8) return;

        for (int i = 0; i < 2; i++)
        {
            float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(40f, 70f);
            float x = player.transform.position.x + Mathf.Cos(ang) * dist;
            float z = player.transform.position.z + Mathf.Sin(ang) * dist;
            if (wg.GetSlope(x, z, 1f) > 0.9f) continue;

            var go = new GameObject("NightWolf");
            go.transform.position = new Vector3(x, wg.GetHeight(x, z), z);
            go.AddComponent<Wolf>();
            _nightWolves.Add(go);
            _spawnedTotal++;
        }
        if (_spawnedTotal % 6 == 0)
            Debug.Log($"[Night] ночных волков подходит: {_spawnedTotal} всего");
    }
}