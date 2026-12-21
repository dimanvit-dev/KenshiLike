using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-037: Тайники с записками-подсказками (S.T.A.L.K.E.R.). Скрытые схроны с ценным лутом
/// и запиской, указывающей на следующий тайник или опасность. Упрощённо: 3–6 тайников
/// (200–800 м от старта), подбор ≤2 м → лут (золото 30–60 + железо 1–2) + записка
/// (указание на следующий тайник или предупреждение об опасности).
/// </summary>
public static class StashCaches
{
    public class Stash
    {
        public Vector3 Position;
        public bool Found;
        public string Note; // текст записки

        public Stash(Vector3 pos, string note)
        {
            Position = pos; Note = note;
        }
    }

    private static readonly List<Stash> _stashes = new List<Stash>();
    private static readonly string[] _notes = new[]
    {
        "Прячься в болоте — сталкеры ищут.",
        "Северный холм — там безопасно.",
        "Ловушка у дерева — обойди.",
        "Западный ручей — вода чистая.",
        "Восточные камни — обзор отличный.",
        "Южная пещера — Danger! Мутанты."
    };

    /// <summary>Все тайники сессии (для тестов).</summary>
    public static IReadOnlyList<Stash> All => _stashes;

    /// <summary>Сгенерировать тайники при новой игре (3–6 штук, 200–800 м от старта).</summary>
    public static void GenerateForNewGame()
    {
        _stashes.Clear();

        int count = Random.Range(3, 7);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(200f, 800f);
            Vector2 flat = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            var wg = WorldGenerator.Instance;
            float y = wg != null ? wg.GetHeight(flat.x, flat.y) : 0f;
            Vector3 pos = new Vector3(flat.x, y, flat.y);

            string note = _notes[Random.Range(0, _notes.Length)];
            _stashes.Add(new Stash(pos, note));
        }

        Debug.Log($"[StashCaches] сгенерировано тайников: {_stashes.Count}");
    }

    /// <summary>Вызывается каждый кадр из StashCachesDriver: подбор тайника при входе в 2 м.</summary>
    public static void Tick()
    {
        var player = GameObject.Find("Player");
        if (player == null) return;

        foreach (var stash in _stashes)
        {
            if (stash.Found) continue;

            float dist = Vector3.Distance(player.transform.position, stash.Position);
            if (dist <= 2f)
            {
                stash.Found = true;

                // Лут: золото 30–60 + железо 1–2
                int gold = Random.Range(30, 61);
                int iron = Random.Range(1, 3);
                Inventory.Add("золото", gold);
                Inventory.Add("железо", iron);

                ControlsHint.Notice($"📦 Тайник найден: +{gold} золота, +{iron} железа");
                ControlsHint.Notice($"Записка: «{stash.Note}»");
                WorldEventFeed.Report("Тайник найден", 0, stash.Position);
                Debug.Log($"[StashCaches] тайник найден: золото {gold}, железо {iron}, записка: {stash.Note}");
            }
        }
    }

    /// <summary>T-037: форсировать тайник у героя (для теста -stashcache).</summary>
    public static Stash ForceSpawnStashAtHero()
    {
        var player = GameObject.Find("Player");
        if (player == null) return null;

        var wg = WorldGenerator.Instance;
        Vector3 pos = player.transform.position;
        float y = wg != null ? wg.GetHeight(pos.x, pos.z) : pos.y;
        Vector3 center = new Vector3(pos.x, y, pos.z);

        var stash = new Stash(center, "Тестовая записка");
        _stashes.Add(stash);
        Debug.Log("[StashCaches] тестовый тайник у героя");
        return stash;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _stashes.Clear();
}

/// <summary>Драйвер тайников.</summary>
public class StashCachesDriver : MonoBehaviour
{
    private void Start() => StashCaches.GenerateForNewGame();
    private void Update() => StashCaches.Tick();
}