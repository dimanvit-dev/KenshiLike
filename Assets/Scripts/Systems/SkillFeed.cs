using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-381 (HB22): лента навыков — очередь всплывающих сообщений о повышении навыка/ранга/качества/находках
/// с цветами, лимит и время жизни.
/// API: Push(message, color), TickFeed(dt), ActiveMessages(), MessageCount().
/// Отображение: ControlsHint.OnGUI (нижняя часть экрана,.stack от старых к новым).
/// Интегрируется с MasteryTicker (T-309), Equipment (качество), LootChest/RuinLoot (находки).
/// </summary>
public static class SkillFeed
{
    public class FeedMessage
    {
        public string text;
        public Color color;
        public float age;        // сколько секунд прошло
        public float lifetime;   // время жизни (сек)
    }

    private static readonly List<FeedMessage> _messages = new List<FeedMessage>();
    private const int MaxMessages = 5;          // лимит одновременных сообщений
    private const float DefaultLifetime = 4f;   // время жизни по умолчанию (сек)

    private static int _pushedCount;

    /// <summary>Сколько сообщений добавлено (для самопроверки).&lt;/summary&gt;
    public static int PushedCount => _pushedCount;

    /// <summary>Активные сообщения (не истекшие).&lt;/summary&gt;
    public static List<FeedMessage> ActiveMessages() => _messages.FindAll(m => m.age < m.lifetime);
    /// <summary>Количество активных сообщений.&lt;/summary&gt;
    public static int MessageCount() => ActiveMessages().Count;

    /// <summary>Добавить сообщение в ленту: текст, цвет, время жизни; при переполнении — удалить самое старое.&lt;/summary&gt;
    public static void Push(string message, Color color, float lifetime = DefaultLifetime, bool silent = false)
    {
        if (string.IsNullOrEmpty(message)) return;

        // Лимит: если сообщений больше MaxMessages — удалить самое старое
        while (_messages.Count >= MaxMessages)
            _messages.RemoveAt(0);

        _messages.Add(new FeedMessage
        {
            text = message,
            color = color,
            age = 0f,
            lifetime = lifetime
        });
        _pushedCount++;

        if (!silent) Debug.Log($"[SkillFeed] сообщение: {message}");
    }

    /// <summary>Тик ленты: увеличить возраст сообщений, удалить истекшие.&lt;/summary&gt;
    public static void TickFeed(float deltaTime)
    {
        for (int i = _messages.Count - 1; i >= 0; i--)
        {
            _messages[i].age += deltaTime;
            if (_messages[i].age >= _messages[i].lifetime)
                _messages.RemoveAt(i);
        }
    }

    /// <summary>Сброс при новой игре.&lt;/summary&gt;
    public static void ResetForNewGame()
    {
        _messages.Clear();
        _pushedCount = 0;
        Debug.Log("[SkillFeed] сброшено при новой игре");
    }
}