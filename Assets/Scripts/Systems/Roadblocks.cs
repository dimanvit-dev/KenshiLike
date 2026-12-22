using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-067: Патрули и блокпосты на дорогах (Starsector). Вражеские и фракционные патрули
/// перекрывают проходы, требуют пошлину или пропуск; можно договориться или прорваться. Упрощённо:
/// — раз в 3–6 минут случайный «блокпост» появляется в 50–150 м от героя (невидимая точка);
/// — если герой проходит ≤ 5 м от блокпоста:
///   • есть «пропуск» (T-068: покупка у торговца) → бесплатный проход;
///   • нет пропуска → требование пошлины 20 золота (авто-списание при подходе);
///   • если золота нет → 30% шанс прорваться (герой получает 10 HP урона) или задержан (−10 золота, −1 репутации фракции).
/// — блокпост исчезает через 60 с или после прохождения.
/// </summary>
public static class Roadblocks
{
    public class Roadblock
    {
        public Vector3 Position;
        public float SpawnTime;
        public bool Passed;

        public Roadblock(Vector3 pos) { Position = pos; SpawnTime = Time.time; }
    }

    private static readonly List<Roadblock> _roadblocks = new List<Roadblock>();
    private static float _nextSpawnTime = -1f;
    private static int _passed;
    private static int _paid;
    private static int _failed;

    /// <summary>Сколько блокпостов пройдено.</summary>
    public static int Passed => _passed;
    /// <summary>Сколько раз уплачена пошлина.</summary>
    public static int Paid => _paid;
    /// <summary>Сколько раз не удалось пройти (потерян штраф).</summary>
    public static int Failed => _failed;

    /// <summary>Все блокпосты сессии (для тестов).</summary>
    public static IReadOnlyList<Roadblock> All => _roadblocks;

    /// <summary>Вызывается каждый кадр из RoadblocksDriver.</summary>
    public static void Tick()
    {
        // Появление блокпоста: раз в 3–6 минут
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(180f, 360f);
        if (Time.time >= _nextSpawnTime && _roadblocks.Count < 3)
        {
            SpawnRoadblock();
            _nextSpawnTime = Time.time + Random.Range(180f, 360f);
        }

        // Удаление старых блокпостов (> 60 с)
        for (int i = _roadblocks.Count - 1; i >= 0; i--)
        {
            if (Time.time - _roadblocks[i].SpawnTime > 60f)
                _roadblocks.RemoveAt(i);
        }

        var player = GameObject.Find("Player");
        if (player == null) return;

        // Проверка прохождения блокпоста
        foreach (var rb in _roadblocks)
        {
            if (rb.Passed) continue;
            if (Vector3.Distance(player.transform.position, rb.Position) <= 5f)
            {
                rb.Passed = true;
                TryPass(player.transform.position);
            }
        }
    }

    private static void SpawnRoadblock()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(50f, 150f);
        Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        Vector3 pos = new Vector3(flat.x, y, flat.y);

        _roadblocks.Add(new Roadblock(pos));
        ControlsHint.Notice("⚠️ Патрульный блокпост в 50–150 м: нужна пошлина 20 золота или пропуск");
        WorldEventFeed.Report("Блокпост на пути", 1, pos);
        Debug.Log($"[Roadblocks] блокпост: ({pos.x:0}, {pos.z:0})");
    }

    private static void TryPass(Vector3 heroPos)
    {
        // TODO: T-068: если есть «пропуск» (покупается у торговца) — бесплатный проход
        // Упрощённо: всегда требовать пошлину 20 золота

        if (Inventory.Get("золото") >= 20)
        {
            Inventory.Remove("золото", 20);
            _paid++;
            ControlsHint.Notice("💰 Пошлина уплачена: −20 золота");
            WorldEventFeed.Report("Пошлина уплачена", 0, heroPos);
            Debug.Log($"[Roadblocks] пошлина: −20 золота");
            return;
        }

        // Нет золота: 30% шанс прорваться (−10 HP), иначе задержан (−10 золота если есть, −1 репутации)
        if (Random.value < 0.30f)
        {
            var player = GameObject.Find("Player");
            var combat = player != null ? player.GetComponent<SwordCombat>() : null;
            if (combat != null) combat.TakeDamage(10f);
            _failed++;
            ControlsHint.Notice("⚠️ Прорвался через блокпост: −10 HP");
            WorldEventFeed.Report("Прорыв блокпоста", 1, heroPos);
            Debug.Log($"[Roadblocks] прорыв: −10 HP");
        }
        else
        {
            int fine = Mathf.Min(10, Inventory.Get("золото"));
            if (fine > 0) Inventory.Remove("золото", fine);
            Reputation.Add(Faction.Neutral, -1);
            _failed++;
            ControlsHint.Notice($"⚠️ Задержан патрулём: штраф {fine} золота, Нейтралы −1");
            WorldEventFeed.Report("Задержание патрулём", 1, heroPos);
            Debug.Log($"[Roadblocks] задержание: штраф {fine}");
        }
    }

    /// <summary>T-067: форсировать появление блокпоста (для теста -roadblocktest).</summary>
    public static void ForceSpawnRoadblock() => SpawnRoadblock();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _roadblocks.Clear();
        _nextSpawnTime = -1f;
        _passed = 0;
        _paid = 0;
        _failed = 0;
    }
}

/// <summary>Драйвер блокпостов.</summary>
public class RoadblocksDriver : MonoBehaviour
{
    private void Update() => Roadblocks.Tick();
}