using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-090: Расследования и поиски пропавших (Red Dead Redemption 2). NPC просит найти человека,
/// долг или след; нужно идти по подсказкам и опрашивать свидетелей. Упрощённо:
/// — раз в 10–20 минут появляется «расследование»: NPC просит найти пропавшего (имя, последняя
///   известная точка в 100–300 м от героя);
/// — след: 1–3 «улики» (невидимые точки вдоль пути к пропавшему); подбор улики ≤3 м → прогресс;
/// — все улики собраны → пропавший найден: награда (золото 40 + репутация +1);
/// — отказ/забвение → расследование исчезает через 5 минут.
/// </summary>
public static class MissingPersons
{
    public class Case
    {
        public string Name;             // имя пропавшего
        public Vector3 LastSeen;        // последняя известная точка
        public List<Vector3> Clues;    // улики (1–3 точки вдоль пути)
        public int CluesFound;          // сколько улик найдено
        public float SpawnTime;
        public bool Resolved;

        public Case(string name, Vector3 lastSeen)
        {
            Name = name;
            LastSeen = lastSeen;
            Clues = new List<Vector3>();
            CluesFound = 0;
            SpawnTime = Time.time;
        }
    }

    private static readonly List<Case> _cases = new List<Case>();
    private static float _nextSpawnTime = -1f;
    private static int _found;
    private static int _failed;

    /// <summary>Сколько пропавших найдено.</summary>
    public static int Found => _found;
    /// <summary>Сколько расследований провалено.</summary>
    public static int Failed => _failed;
    /// <summary>Все дела сессии (для тестов).</summary>
    public static IReadOnlyList<Case> All => _cases;

    /// <summary>Вызывается каждый кадр из MissingPersonsDriver.</summary>
    public static void Tick()
    {
        // Появление расследования: раз в 10–20 минут
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(600f, 1200f);
        if (Time.time >= _nextSpawnTime && _cases.Count < 2)
        {
            SpawnCase();
            _nextSpawnTime = Time.time + Random.Range(600f, 1200f);
        }

        // Удаление старых дел (> 5 минут без прогресса)
        for (int i = _cases.Count - 1; i >= 0; i--)
        {
            if (Time.time - _cases[i].SpawnTime > 300f)
            {
                _failed++;
                _cases.RemoveAt(i);
            }
        }

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Подбор улик при подходе ≤3 м
        foreach (var c in _cases)
        {
            if (c.Resolved) continue;

            for (int i = c.Clues.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(player.transform.position, c.Clues[i]) <= 3f)
                {
                    c.Clues.RemoveAt(i);
                    c.CluesFound++;
                    Debug.Log($"[MissingPersons] улика найдена: {c.Name} ({c.CluesFound}/3)");

                    if (c.Clues.Count == 0)
                    {
                        c.Resolved = true;
                        _found++;
                        Inventory.Add("золото", 40, false);
                        Reputation.Add(Faction.Neutral, 1);
                        ControlsHint.Notice($"🔍 Пропавший найден: {c.Name} — +40 золота, +1 репутации");
                        WorldEventFeed.Report("Пропавший найден", 0, c.LastSeen);
                    }
                }
            }
        }
    }

    private static void SpawnCase()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(100f, 300f);
        Vector2 flat = new Vector2(heroPos.x + Mathf.Cos(angle) * dist, heroPos.z + Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 lastSeen = new Vector3(flat.x, y, flat.y);

        string[] names = { "Кузнец борис", "Ткачиха мария", "Торговец пётр", "Пастух иван" };
        string name = names[Random.Range(0, names.Length)];

        var caseObj = new Case(name, lastSeen);

        // Улики: 1–3 точки вдоль пути от героя к последней известной точке
        int clueCount = Random.Range(1, 4);
        for (int i = 1; i <= clueCount; i++)
        {
            float t = i / (clueCount + 1f);
            Vector2 clueFlat = Vector2.Lerp(new Vector2(heroPos.x, heroPos.z), new Vector2(lastSeen.x, lastSeen.z), t);
            float clueY = wg != null ? wg.GetHeight(clueFlat.x, clueFlat.y) : 0f;
            caseObj.Clues.Add(new Vector3(clueFlat.x, clueY, clueFlat.y));
        }

        _cases.Add(caseObj);
        ControlsHint.Notice($"🔍 Расследование: пропал {name} (последняя точка в {dist:0} м, улик: {clueCount})");
        WorldEventFeed.Report($"Пропал: {name}", 0, lastSeen);
        Debug.Log($"[MissingPersons] дело: {name}, улик={clueCount}");
    }

    /// <summary>T-090: форсировать дело (для теста -missingtest).</summary>
    public static void ForceSpawnCase() => SpawnCase();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _cases.Clear();
        _nextSpawnTime = -1f;
        _found = 0;
        _failed = 0;
    }
}

/// <summary>Драйвер расследований.</summary>
public class MissingPersonsDriver : MonoBehaviour
{
    private void Update() => MissingPersons.Tick();
}