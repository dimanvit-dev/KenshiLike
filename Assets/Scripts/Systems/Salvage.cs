using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-064: Сальваж обломков и руин (Starsector). Разбор разбитых роботов, рухляди и руин
/// даёт железо и детали, но может потревожить ловушки или врагов. Упрощённо: 8–15 «обломков»
/// (100–600 м от старта) + пополнение раз в 2–4 минуты; подбор ≤ 2 м → +1–3 железа,
/// 20% — ловушка (10 HP урона hero), 10% — тревога (спавн мутантов ночью не различается).
/// </summary>
public static class Salvage
{
    public class Wreck
    {
        public Vector3 Position;
        public bool Salvaged;

        public Wreck(Vector3 pos) { Position = pos; }
    }

    private static readonly List<Wreck> _wrecks = new List<Wreck>();
    private static float _nextSpawnTime = -1f;

    /// <summary>Все обломки сессии (для тестов).</summary>
    public static IReadOnlyList<Wreck> All => _wrecks;

    /// <summary>Сгенерировать обломки при новой игре (8–15 штук, 100–600 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _wrecks.Clear();
        int count = Random.Range(8, 16);
        for (int i = 0; i < count; i++) _wrecks.Add(NewWreck());
        _nextSpawnTime = -1f;
        Debug.Log($"[Salvage] сгенерировано обломков: {_wrecks.Count}");
    }

    private static Wreck NewWreck()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(100f, 600f);
        Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

        var wg = WorldGenerator.Instance;
        float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
        return new Wreck(new Vector3(flat.x, y, flat.y));
    }

    /// <summary>Вызывается каждый кадр из SalvageDriver: подбор ≤ 2 м → железо + риск.</summary>
    public static void Tick()
    {
        // Пополнение: раз в 2–4 минуты (максимум 20 обломков)
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(120f, 240f);
        if (Time.time >= _nextSpawnTime)
        {
            _nextSpawnTime = Time.time + Random.Range(120f, 240f);
            if (_wrecks.Count < 20) _wrecks.Add(NewWreck());
        }

        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var wreck in _wrecks)
        {
            if (wreck.Salvaged) continue;
            if (Vector3.Distance(player.transform.position, wreck.Position) > 2f) continue;

            wreck.Salvaged = true;
            DoSalvage(player, wreck.Position);
        }
    }

    private static void DoSalvage(GameObject player, Vector3 pos)
    {
        // Базовый доход: железо 1–3
        int iron = Random.Range(1, 4);
        Inventory.Add("железо", iron, false);

        // Риск 20%: ловушка — 10 HP урона
        if (Random.value < 0.20f)
        {
            var combat = player.GetComponent<SwordCombat>();
            if (combat != null) combat.TakeDamage(10f);
            ControlsHint.Notice("⚠️ Ловушка в обломках: −10 HP");
            WorldEventFeed.Report("Ловушка в обломках", 1, pos);
            Debug.Log($"[Salvage] ловушка: +{iron} железа, −10 HP");
            return;
        }

        // Риск 10%: тревога — мутанты (ночью опаснее, но спавн общий)
        if (Random.value < 0.10f)
        {
            NightMutants.ForceSpawnMutants();
            ControlsHint.Notice("⚠️ Разбор обломков привлёк мутантов!");
            WorldEventFeed.Report("Тревога сальважа", 1, pos);
            Debug.Log($"[Salvage] тревога: +{iron} железа, мутанты");
            return;
        }

        ControlsHint.Notice($"🔧 Обломки разобраны: +{iron} железа");
        Debug.Log($"[Salvage] сальваж: +{iron} железа");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _wrecks.Clear();
        _nextSpawnTime = -1f;
    }
}

/// <summary>Драйвер сальважа.</summary>
public class SalvageDriver : MonoBehaviour
{
    private void Update() => Salvage.Tick();
}