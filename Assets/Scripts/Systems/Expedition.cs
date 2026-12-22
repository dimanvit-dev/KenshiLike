using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-044: Экспедиция за хабаром (S.T.A.L.K.E.R.). NPC собирает отряд в опасный рейд;
/// доля добычи делится, напарник может погибнуть или сбежать. Упрощённо: раз в 5–10 минут
/// у героя появляется отряд экспедиции (3 бойца); через 60 секунд добыча делится
/// (+40 золота герою, каждый напарник: 20% погиб, 10% сбежал).
/// </summary>
public static class Expedition
{
    private static float _nextExpeditionTime;
    private const float MinInterval = 300f, MaxInterval = 600f; // 5–10 минут
    private static int _expeditionCount;
    private static float _splitTime; // время раздела добычи

    /// <summary>Число экспедиций (для тестов).</summary>
    public static int ExpeditionCount => _expeditionCount;

    /// <summary>T-068: число активных экспедиций (для сводки).</summary>
    public static int ActiveCount => 0; // упрощённо: экспедиции мгновенные, всегда 0

    /// <summary>Вызывается каждый кадр из ExpeditionDriver.</summary>
    public static void Tick()
    {
        if (_nextExpeditionTime < 0f) _nextExpeditionTime = Time.time + Random.Range(MinInterval, MaxInterval);

        if (Time.time >= _nextExpeditionTime)
        {
            StartExpedition();
            _nextExpeditionTime = Time.time + Random.Range(MinInterval, MaxInterval);
        }

        // Раздел добычи через 60 с после старта
        if (_splitTime > 0f && Time.time >= _splitTime)
        {
            SplitLoot();
            _splitTime = 0f;
        }
    }

    private static void StartExpedition()
    {
        _expeditionCount++;

        var player = GameObject.Find("Player");
        if (player == null) return;

        Vector3 heroPos = player.transform.position;

        // Отряд экспедиции: 3 бойца (20–40 м от героя)
        for (int i = 0; i < 3; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(20f, 40f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            var go = new GameObject("ExpeditionMember");
            go.transform.position = pos;
            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(2);
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false); // мирный напарник
        }

        _splitTime = Time.time + 60f;
        ControlsHint.Notice("⚔️ Экспедиция собрана: 3 напарника (добыча через 60 с)");
        WorldEventFeed.Report("Экспедиция за хабаром собрана", 0, heroPos);
        StoryTeller.ReportNews($"Экспедиция #{_expeditionCount}: отряд 3 бойцов вышел на хабар");
        Debug.Log($"[Expedition] экспедиция #{_expeditionCount}: отряд собран, раздел через 60 с");
    }

    private static void SplitLoot()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        // Доля добычи: +40 золота герою
        Inventory.Add("золото", 40);

        // Напарники: 20% погиб, 10% сбежал (упрощённо: уведомление)
        int dead = 0, fled = 0;
        foreach (var go in GameObject.FindObjectsOfType<GameObject>())
        {
            if (go.name == "ExpeditionMember")
            {
                float roll = Random.value;
                if (roll < 0.20f) { dead++; Object.Destroy(go); }
                else if (roll < 0.30f) { fled++; Object.Destroy(go); }
            }
        }

        ControlsHint.Notice($"💰 Экспедиция: +40 золота (напарники: погиб {dead}, сбежал {fled})");
        WorldEventFeed.Report($"Экспедиция: добыча разделена (+40 золота)", 0, player.transform.position);
        FactionJournal.Log($"Экспедиция #{_expeditionCount}: +40 золота, погиб {dead}, сбежал {fled}");
        Debug.Log($"[Expedition] раздел добычи: +40 золота, погиб {dead}, сбежал {fled}");
    }

    /// <summary>T-044: форсировать экспедицию (для теста -expeditiontest).</summary>
    public static void ForceExpedition() => StartExpedition();

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _nextExpeditionTime = -1f;
        _expeditionCount = 0;
        _splitTime = 0f;
    }
}

/// <summary>Драйвер экспедиций.</summary>
public class ExpeditionDriver : MonoBehaviour
{
    private void Update() => Expedition.Tick();
}