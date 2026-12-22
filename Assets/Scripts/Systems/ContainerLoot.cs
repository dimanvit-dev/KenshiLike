using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-048: Обыск домов и контейнеров (Project Zomboid). В городах и руинах есть дома со
/// шкафами, кухнями и подвалами, где можно найти еду, ткани и инструменты. Упрощённо:
/// 5–10 контейнеров (200–600 м от старта), подбор ≤2 м → случайный лут (еда/ткани/железо).
/// </summary>
public static class ContainerLoot
{
    public class Container
    {
        public Vector3 Position;
        public bool Looted;

        public Container(Vector3 pos)
        {
            Position = pos;
        }
    }

    private static readonly List<Container> _containers = new List<Container>();
    private static readonly string[] _lootItems = new[] { "еда", "ткань", "железо" };

    /// <summary>Все контейнеры сессии (для тестов).</summary>
    public static IReadOnlyList<Container> All => _containers;

    /// <summary>Сгенерировать контейнеры при новой игре (5–10 штук, 200–600 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _containers.Clear();

        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 600f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            _containers.Add(new Container(pos));
        }

        Debug.Log($"[ContainerLoot] сгенерировано контейнеров: {_containers.Count}");
    }

    /// <summary>Вызывается каждый кадр из ContainerLootDriver: подбор ≤2 м → лут.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var container in _containers)
        {
            if (container.Looted) continue;

            float dist = Vector3.Distance(player.transform.position, container.Position);
            if (dist <= 2f)
            {
                container.Looted = true;

                // Случайный лут: 1–3 предмета (еда/ткань/железо)
                int count = Random.Range(1, 4);
                string lootSummary = "";
                for (int i = 0; i < count; i++)
                {
                    string item = _lootItems[Random.Range(0, _lootItems.Length)];
                    int amount = Random.Range(1, 3);
                    Inventory.Add(item, amount);
                    lootSummary += $" {item}×{amount}";
                }

                ControlsHint.Notice($"📦 Контейнер обыскан:{lootSummary}");
                WorldEventFeed.Report("Контейнер обыскан", 0, container.Position);
                Debug.Log($"[ContainerLoot] контейнер обыскан: {lootSummary}");
            }
        }
    }

    /// <summary>T-048: форсировать контейнер у героя (для теста -containerloot).</summary>
    public static Container ForceSpawnContainerAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var container = new Container(center);
        _containers.Add(container);
        Debug.Log("[ContainerLoot] тестовый контейнер у героя");
        return container;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _containers.Clear();
}

/// <summary>Драйвер контейнеров.</summary>
public class ContainerLootDriver : MonoBehaviour
{
    private void Start() => ContainerLoot.GenerateForNewGame();
    private void Update() => ContainerLoot.Tick();
}