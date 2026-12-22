using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-073: Мини-истории в POI (Gothic / Elex). У каждого POI есть записка, сценка или выбор,
/// объясняющие, что здесь случилось и кто оставил лут. Упрощённо:
/// — 5–10 «историй» спавнятся в 100–300 м от героя (записка/сценка/выбор);
/// — если герой подходит ≤3 м — читает/смотрит историю (уведомление + лог);
/// — некоторые истории дают награду (железо/ткань) или репутацию.
/// </summary>
public static class PoiStories
{
    public class Story
    {
        public string Text; // текст записки/сценки
        public Vector3 Position;
        public string Reward; // "железо", "ткань", "" (нет награды)
        public bool Read;

        public Story(string text, Vector3 pos, string reward)
        {
            Text = text;
            Position = pos;
            Reward = reward;
        }
    }

    private static readonly List<Story> _stories = new List<Story>();
    private static int _read;

    /// <summary>Сколько историй прочитано.</summary>
    public static int Read => _read;

    /// <summary>Все истории сессии (для тестов).</summary>
    public static IReadOnlyList<Story> All => _stories;

    /// <summary>Сгенерировать истории при новой игре (5–10 штук, 100–300 м от героя).</summary>
    public static void GenerateForNewGame()
    {
        _stories.Clear();
        _read = 0;

        string[] texts = new[]
        {
            "Здесь был лагерь бандитов. Они ушли, оставив припасы.",
            "Эта руина была городом древней цивилизации. Сейчас — руины.",
            "Костёр всё ещё тлеет. Кто-то был здесь недавно.",
            "Лут спрятан под камнем. Аккуратнее с ловушкой!",
            "Дом торговца. Справа — подвал, слева — чердак."
        };
        string[] rewards = new[] { "железо", "ткань", "" };

        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 300f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            string text = texts[Random.Range(0, texts.Length)];
            string reward = rewards[Random.Range(0, rewards.Length)];

            _stories.Add(new Story(text, pos, reward));
        }

        Debug.Log($"[PoiStories] сгенерировано историй: {_stories.Count}");
    }

    /// <summary>Вызывается каждый кадр из PoiStoriesDriver: чтение при подходе ≤3 м.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var story in _stories)
        {
            if (story.Read) continue;

            float dist = Vector3.Distance(player.transform.position, story.Position);
            if (dist <= 3f)
            {
                story.Read = true;
                _read++;
                ControlsHint.Notice($"📜 История: {story.Text}");
                WorldEventFeed.Report("История в POI", 0, story.Position);

                // Награда (если есть)
                if (!string.IsNullOrEmpty(story.Reward))
                {
                    Inventory.Add(story.Reward, 1, false);
                    Debug.Log($"[PoiStories] прочитано #{_read}: {story.Text}, награда: {story.Reward}");
                }
                else
                {
                    Debug.Log($"[PoiStories] прочитано #{_read}: {story.Text}");
                }
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _stories.Clear();
        _read = 0;
    }
}

/// <summary>Драйвер историй в POI.</summary>
public class PoiStoriesDriver : MonoBehaviour
{
    private void Update() => PoiStories.Tick();
}