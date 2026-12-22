using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-085: Случайные встречи-незнакомцы (Red Dead Redemption 2). На дороге встречаются путники
/// с проблемами (сломанная повозка, раненый, ловушка); выбор даёт награду или риск. Упрощённо:
/// — раз в 5–10 минут случайная встреча появляется в 30–100 м от героя (невидимая точка);
/// — тип встречи: сломанная повозка (нужен ремонт: ткань 1 → награда золото 30),
///   раненый (нужны бинты 1 → награда золото 20 + репутация +1), ловушка (риск: −10 HP или
///   шанс 50% избежать → награда железо 2);
/// — помощь автоматически при подходе ≤3 м (если ресурсы есть); отказ — встреча исчезает.
/// </summary>
public static class StrangerEncounters
{
    public class Encounter
    {
        public Vector3 Position;
        public string Type; // "повозка", "раненый", "ловушка"
        public float SpawnTime;
        public bool Resolved;

        public Encounter(Vector3 pos, string type)
        {
            Position = pos;
            Type = type;
            SpawnTime = Time.time;
        }
    }

    private static readonly List<Encounter> _encounters = new List<Encounter>();
    private static float _nextSpawnTime = -1f;
    private static int _helped;
    private static int _hurt;

    /// <summary>Сколько встреч помогли.</summary>
    public static int Helped => _helped;
    /// <summary>Сколько раз герой пострадал (ловушка).</summary>
    public static int Hurt => _hurt;
    /// <summary>Все встречи сессии (для тестов).</summary>
    public static IReadOnlyList<Encounter> All => _encounters;

    /// <summary>Вызывается каждый кадр из StrangerEncountersDriver.</summary>
    public static void Tick()
    {
        // Появление встречи: раз в 5–10 минут
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(300f, 600f);
        if (Time.time >= _nextSpawnTime && _encounters.Count < 2)
        {
            SpawnEncounter();
            _nextSpawnTime = Time.time + Random.Range(300f, 600f);
        }

        // Удаление старых встреч (> 120 с)
        for (int i = _encounters.Count - 1; i >= 0; i--)
        {
            if (Time.time - _encounters[i].SpawnTime > 120f)
                _encounters.RemoveAt(i);
        }

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Проверка помощи при подходе ≤3 м
        foreach (var enc in _encounters)
        {
            if (enc.Resolved) continue;
            if (Vector3.Distance(player.transform.position, enc.Position) <= 3f)
            {
                enc.Resolved = true;
                TryHelp(enc, player.transform.position);
            }
        }
    }

    private static void SpawnEncounter()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(30f, 100f);
        Vector2 flat = new Vector2(heroPos.x + Mathf.Cos(angle) * dist, heroPos.z + Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 pos = new Vector3(flat.x, y, flat.y);

        string[] types = new[] { "повозка", "раненый", "ловушка" };
        string type = types[Random.Range(0, types.Length)];

        _encounters.Add(new Encounter(pos, type));
        ControlsHint.Notice($"👤 Встреча: незнакомец с проблемой ({type}) в {dist:0} м");
        WorldEventFeed.Report($"Встреча: {type}", 0, pos);
        Debug.Log($"[StrangerEncounters] встреча: {type}, ({pos.x:0}, {pos.z:0})");
    }

    private static void TryHelp(Encounter enc, Vector3 heroPos)
    {
        switch (enc.Type)
        {
            case "повозка":
                // Нужна ткань 1 → награда золото 30
                if (Inventory.Get("ткань") >= 1)
                {
                    Inventory.Remove("ткань", 1);
                    Inventory.Add("золото", 30, false);
                    _helped++;
                    ControlsHint.Notice("🔧 Повозка починена: +30 золота");
                    WorldEventFeed.Report("Повозка починена", 0, heroPos);
                }
                else
                {
                    ControlsHint.Notice("❌ Нужна ткань для ремонта повозки");
                }
                break;

            case "раненый":
                // Нужны бинты 1 → награда золото 20 + репутация +1
                if (Inventory.Get(Healing.BandageItem) >= 1)
                {
                    Inventory.Remove(Healing.BandageItem, 1);
                    Inventory.Add("золото", 20, false);
                    Reputation.Add(Faction.Neutral, 1);
                    _helped++;
                    ControlsHint.Notice("🩹 Раненый перевязан: +20 золота, +1 репутации");
                    WorldEventFeed.Report("Раненый перевязан", 0, heroPos);
                }
                else
                {
                    ControlsHint.Notice("❌ Нужны бинты для раненого");
                }
                break;

            case "ловушка":
                // Риск: −10 HP или 50% шанс избежать → награда железо 2
                if (Random.value < 0.5f)
                {
                    Inventory.Add("железо", 2, false);
                    _helped++;
                    ControlsHint.Notice("🪤 Ловушка обезврежена: +2 железа");
                    WorldEventFeed.Report("Ловушка обезврежена", 0, heroPos);
                }
                else
                {
                    var player = GameObject.Find("Player");
                    var combat = player != null ? player.GetComponent<SwordCombat>() : null;
                    if (combat != null) combat.TakeDamage(10f);
                    _hurt++;
                    ControlsHint.Notice("💥 Ловушка сработала: −10 HP");
                    WorldEventFeed.Report("Ловушка сработала", 1, heroPos);
                }
                break;
        }
    }

    /// <summary>T-085: форсировать встречу (для теста -strangerstest).</summary>
    public static void ForceSpawnEncounter() => SpawnEncounter();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _encounters.Clear();
        _nextSpawnTime = -1f;
        _helped = 0;
        _hurt = 0;
    }
}

    /// <summary>Драйвер встреч-незнакомцев.</summary>
    public class StrangerEncountersDriver : MonoBehaviour
    {
        private void Update() => StrangerEncounters.Tick();
    }