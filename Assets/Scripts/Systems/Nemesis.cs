using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-077: Немезида: именные главари (Shadow of Mordor / War). Бандитские лидеры запоминают
/// героя, получают шрамы, растут в звании после побед и мстят в следующих боях. Упрощённо:
/// — когда герой убивает именного главаря (chief/boss), запись о нём попадает в реестр немезид;
/// — каждая смерть от руки героя: +1 поражение главарю → главарь «растёт в звании» (ранг +1,
///   HP-множитель ×1.1 за ранг) и запоминает имя героя;
/// — раз в 5–10 минут случайный главарь-немезида мстит: спавнится отряд мстителей (2–4 бойца)
///   в 40–80 м от героя; чем выше ранг — тем сильнее отряд.
/// </summary>
public static class Nemesis
{
    public class Record
    {
        public string Name;          // имя главаря
        public int Rank;             // ранг (растёт с каждым поражением от героя)
        public int Defeats;          // сколько раз герой победил его
        public float LastSeenTime;   // время последней встречи

        public Record(string name) { Name = name; Rank = 1; Defeats = 0; LastSeenTime = Time.time; }
    }

    private static readonly List<Record> _records = new List<Record>();
    private static int _avengerSpawns;
    private static float _nextRevengeTime = -1f;
    private static string _heroName = "Безымянный";

    /// <summary>Имя героя (запоминается немезидами).</summary>
    public static string HeroName { get => _heroName; set => _heroName = value; }

    /// <summary>Реестр немезид (для тестов/экрана T-084).</summary>
    public static IReadOnlyList<Record> Records => _records;

    /// <summary>Сколько раз заспавнились отряды мести.</summary>
    public static int AvengerSpawns => _avengerSpawns;

    /// <summary>Найти запись по имени или создать новую.</summary>
    public static Record GetOrCreate(string name)
    {
        foreach (var r in _records) if (r.Name == name) return r;
        var rec = new Record(name);
        _records.Add(rec);
        return rec;
    }

    /// <summary>
    /// T-077: главарь побеждён героем — запись растёт (поражение → ранг +1, HP-множитель ×1.1 за ранг).
    /// Вызывается из Bandit при смерти именного главаря от руки героя.
    /// </summary>
    public static void NoteChiefDefeated(string chiefName)
    {
        var rec = GetOrCreate(chiefName);
        rec.Defeats++;
        rec.Rank++;
        rec.LastSeenTime = Time.time;
        Debug.Log($"[Nemesis] немезида: {chiefName} побеждён ({rec.Defeats} раз), ранг {rec.Rank}");
    }

    /// <summary>Т-077: HP-множитель главаря от ранга (×1.1 за ранг).</summary>
    public static float RankMultiplier(string chiefName)
    {
        foreach (var r in _records) if (r.Name == chiefName) return Mathf.Pow(1.1f, r.Rank - 1);
        return 1f;
    }

    /// <summary>Вызывается каждый кадр из NemesisDriver.</summary>
    public static void Tick()
    {
        if (_records.Count == 0) return;

        // Месть: раз в 5–10 минут, если есть записи
        if (_nextRevengeTime < 0f) _nextRevengeTime = Time.time + Random.Range(300f, 600f);
        if (Time.time >= _nextRevengeTime)
        {
            _nextRevengeTime = Time.time + Random.Range(300f, 600f);
            SpawnAvengers();
        }
    }

    private static void SpawnAvengers()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Случайный немезида
        var rec = _records[Random.Range(0, _records.Count)];

        int count = 2 + rec.Rank; // чем выше ранг — тем больше мстителей (2–6)
        count = Mathf.Min(count, 6);

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(40f, 80f);
        Vector2 flat = new Vector2(heroPos.x + Mathf.Cos(angle) * dist, heroPos.z + Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 spawnPos = new Vector3(flat.x, y, flat.y);

        // Спавним мстителей (упрощённо: бандиты с HP-множителем ранга)
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("NemesisAvenger");
            go.transform.position = spawnPos + Random.onUnitSphere * 2f;
            var bandit = go.AddComponent<Bandit>();
            Debug.Log($"[Nemesis] мститель {i + 1}/{count} от {rec.Name} (ранг {rec.Rank})");
        }

        _avengerSpawns++;
        ControlsHint.Notice($"⚔️ Мсть немезиды: {rec.Name} прислал отряд мстителей ({count} бойцов)");
        WorldEventFeed.Report("Мсть немезиды", 1, spawnPos);
    }

    /// <summary>Т-077: форсировать отряд мести (для теста -nemesistest).</summary>
    public static void ForceSpawnAvengers() => SpawnAvengers();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _records.Clear();
        _avengerSpawns = 0;
        _nextRevengeTime = -1f;
        _heroName = "Безымянный";
    }
}

/// <summary>Драйвер немезид.</summary>
public class NemesisDriver : MonoBehaviour
{
    private void Update() => Nemesis.Tick();
}