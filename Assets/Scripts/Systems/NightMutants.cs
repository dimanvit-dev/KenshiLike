using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-041: Ночные мутанты, свет и звук (S.T.A.L.K.E.R.). Особая ночная фауна идёт на свет
/// и шум; факел привлекает или отпугивает в зависимости от вида мутанта. Упрощённо:
/// ночью спавнятся 3–5 мутантов (50–100 м от героя), которые идут на свет (факел героя
/// привлекает для одних видов, отпугивает для других). Мутанты — это бандиты с изменённым
/// поведением (агро на свет).
/// </summary>
public static class NightMutants
{
    private static float _nextSpawnTime;
    private const float MinInterval = 180f, MaxInterval = 360f; // M43: 3–6 минут — мутанты реже (было 2–5)
    private static int _spawnCount;

    /// <summary>Число спавнов (для тестов).</summary>
    public static int SpawnCount => _spawnCount;

    /// <summary>Вызывается каждый кадр из NightMutantsDriver.</summary>
    public static void Tick()
    {
        if (_nextSpawnTime < 0f) _nextSpawnTime = Time.time + Random.Range(MinInterval, MaxInterval) * Seasons.NightDangerMul; // T-060: зима опаснее

        // Только ночью
        if (!DayNightCycle.IsNight) return;

        if (Time.time >= _nextSpawnTime)
        {
            SpawnMutants();
            _nextSpawnTime = Time.time + Random.Range(MinInterval, MaxInterval) * Seasons.NightDangerMul; // T-060
        }
    }

    private static void SpawnMutants()
    {
        _spawnCount++;

        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;
        int count = Random.Range(2, 4);   // M43: 2–3 мутанта (было 3–5)

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(50f, 100f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            // Мутант — бандит с изменённым поведением (агро на свет)
            var go = new GameObject("NightMutant");
            go.transform.position = pos;
            var bandit = go.AddComponent<Bandit>();
            bandit.SetFaction(Faction.Neutral); // нейтральный, но агро на свет
            bandit.SetHostile(true); // враждебен

            // TODO: изменить поведение — идти на свет/звук (требует модификации Bandit.cs)
        }

        ControlsHint.Notice($"🌙 Ночные мутанты появились ({count} штук)");
        WorldEventFeed.Report("Ночные мутанты", 1, heroPos);
        StoryTeller.ReportNews($"Ночь принесла мутантов: {count}");
        Debug.Log($"[NightMutants] мутанты заспавнены: {count}");
    }

    /// <summary>T-041: форсировать спавн мутантов (для теста -nightmutanttest).</summary>
    public static void ForceSpawnMutants() => SpawnMutants();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextSpawnTime = -1f;
        _spawnCount = 0;
    }
}

/// <summary>Драйвер ночных мутантов.</summary>
public class NightMutantsDriver : MonoBehaviour
{
    private void Update() => NightMutants.Tick();
}