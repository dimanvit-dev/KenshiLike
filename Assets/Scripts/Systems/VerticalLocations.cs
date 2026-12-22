using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-070: Вертикальные локации и лестницы (Gothic / Elex). Скалы, башни и руины с лестницами
/// и уступами, где спрятаны награды и короткие пути. Упрощённо:
/// — 5–10 «вертикальных точек» (скалы/башни/руины) спавнятся в 100–400 м от героя;
/// — каждая точка имеет «высоту» (10–30 м) и «награду» (железо/ткань/верёвка);
/// — если герой поднимается по лестнице (телепортация на высоту через DebugHooks.MovePlayer),
///   он получает награду и уведомление «Вертикальная локация исследована».
/// </summary>
public static class VerticalLocations
{
    public class VerticalPoint
    {
        public Vector3 Position;
        public float Height; // 10–30 м
        public string Reward; // "железо", "ткань", "верёвка"
        public bool Explored;

        public VerticalPoint(Vector3 pos, float height, string reward)
        {
            Position = pos;
            Height = height;
            Reward = reward;
        }
    }

    private static readonly List<VerticalPoint> _points = new List<VerticalPoint>();
    private static int _explored;

    /// <summary>Сколько вертикальных точек исследовано.</summary>
    public static int Explored => _explored;

    /// <summary>Все вертикальные точки сессии (для тестов).</summary>
    public static IReadOnlyList<VerticalPoint> All => _points;

    /// <summary>Сгенерировать вертикальные точки при новой игре (5–10 штук, 100–400 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _points.Clear();
        _explored = 0;

        int count = Random.Range(5, 11);
        string[] rewards = new[] { "железо", "ткань", "верёвка" };

        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 400f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            float height = Random.Range(10f, 30f);
            string reward = rewards[Random.Range(0, rewards.Length)];

            _points.Add(new VerticalPoint(pos, height, reward));
        }

        Debug.Log($"[VerticalLocations] сгенерировано точек: {_points.Count}");
    }

    /// <summary>Вызывается каждый кадр из VerticalLocationsDriver: проверка подъёма на высоту.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var point in _points)
        {
            if (point.Explored) continue;

            // Герой в 5 м от точки → исследовано (упрощённо: без проверки высоты)
            float dist = Vector3.Distance(player.transform.position, point.Position);

            if (dist <= 5f)
            {
                point.Explored = true;
                _explored++;
                Inventory.Add(point.Reward, 1, false);
                ControlsHint.Notice($"🗼 Вертикальная локация исследована: +1 {point.Reward}");
                WorldEventFeed.Report("Вертикальная локация", 0, point.Position);
                Debug.Log($"[VerticalLocations] исследовано #{_explored}: +1 {point.Reward}");
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _points.Clear();
        _explored = 0;
    }
}

/// <summary>Драйвер вертикальных локаций.</summary>
public class VerticalLocationsDriver : MonoBehaviour
{
    private void Update() => VerticalLocations.Tick();
}