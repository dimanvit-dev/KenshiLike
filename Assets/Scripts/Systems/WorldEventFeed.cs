using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-027: Лента мировых событий (RimWorld). Отдельная от StoryTeller (T-019): здесь —
/// события всего мира (угрозы, награды, встречи) с меткой места. Экран по клавише U.
/// События собираются из всех систем: бандиты, караваны, просители, фауна, POI, фракции.
/// </summary>
public static class WorldEventFeed
{
    private class Entry
    {
        public float Time;
        public string Text;
        public int Threat; // 0 — инфо, 1 — предупреждение, 2 — опасность
        public Vector3? Location; // опциональная метка места

        public Entry(float time, string text, int threat, Vector3? location)
        {
            Time = time;
            Text = text;
            Threat = threat;
            Location = location;
        }
    }

    /// <summary>Событие ленты мировых событий.</summary>
    public struct WorldEvent
    {
        public float Time;
        public string Text;
        public int Threat;
        public Vector3? Location;
    }

    private const int MaxEvents = 50;
    private static readonly List<Entry> _events = new List<Entry>();

    /// <summary>Добавить событие в ленту.</summary>
    public static void Report(string text, int threat = 0, Vector3? location = null)
    {
        _events.Insert(0, new Entry(Time.time, text, threat, location));
        while (_events.Count > MaxEvents) _events.RemoveAt(_events.Count - 1);
        Debug.Log($"[WorldEvent] {text} (угроза {threat})");
    }

    /// <summary>Получить все события (для UI).</summary>
    public static IReadOnlyList<WorldEvent> Events
    {
        get
        {
            var list = new List<WorldEvent>(_events.Count);
            foreach (var e in _events)
                list.Add(new WorldEvent { Time = e.Time, Text = e.Text, Threat = e.Threat, Location = e.Location });
            return list;
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame() => _events.Clear();

    /// <summary>Текст угрозы для цвета.</summary>
    public static string ThreatLabel(int threat)
    {
        switch (threat)
        {
            case 0: return "Инфо";
            case 1: return "Внимание";
            case 2: return "Опасность";
            default: return "?";
        }
    }
}

/// <summary>UI-лента мировых событий (T-027): экран по клавише U.</summary>
public class WorldEventFeedUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private GUIStyle _title, _label, _small;
    private Vector2 _scroll;

    private void Update()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) { IsOpen = false; return; }
        if (Input.GetKeyDown(KeyCode.U)) IsOpen = !IsOpen;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;

        // Стили
        if (_title == null)
        {
            _title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
        }

        float pw = Mathf.Min(600f, Screen.width - 40f);
        float ph = Mathf.Min(500f, Screen.height - 40f);
        var panel = new Rect((Screen.width - pw) * 0.5f, (Screen.height - ph) * 0.5f, pw, ph);
        GUI.Box(panel, "");
        GUI.Label(new Rect(panel.x + 10f, panel.y + 10f, pw - 20f, 30f), "МИРОВЫЕ СОБЫТИЯ", _title);

        _scroll = GUI.BeginScrollView(
            new Rect(panel.x + 10f, panel.y + 50f, pw - 20f, ph - 60f),
            _scroll,
            new Rect(0f, 0f, pw - 40f, WorldEventFeed.Events.Count * 40f));

        int y = 0;
        foreach (var ev in WorldEventFeed.Events)
        {
            string timeStr = $"T+{ev.Time:0}";
            string threatStr = WorldEventFeed.ThreatLabel(ev.Threat);
            string locStr = ev.Location.HasValue ? $" @ ({ev.Location.Value.x:0},{ev.Location.Value.z:0})" : "";
            GUI.Label(new Rect(0f, y, pw - 40f, 20f), $"{timeStr} [{threatStr}]{locStr}", _small);
            GUI.Label(new Rect(10f, y + 18f, pw - 50f, 20f), ev.Text, _label);
            y += 40;
        }

        GUI.EndScrollView();

        // Закрыть
        if (GUI.Button(new Rect(panel.x + pw - 40f, panel.y + 10f, 30f, 30f), "X"))
            IsOpen = false;
    }
}