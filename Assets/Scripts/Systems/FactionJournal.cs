using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-009: Журнал отношений фракций — клавиша **J** открывает экран:
/// репутация каждой фракции (союзная ≥ +25 / враждебная ≤ −25 / нейтральная),
/// состояние лагерей (деморализованы), последние события отношений (последние 20).
/// События пишутся из Reputation.Add (крупные изменения) и BanditCamp (деморализация).
/// </summary>
public class FactionJournal : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private struct Event
    {
        public string day;      // «Сутки N»
        public string text;     // что случилось
        public Event(string day, string text) { this.day = day; this.text = text; }
    }

    private static readonly List<Event> _events = new List<Event>();
    private const int MaxEvents = 20;

    private GUIStyle _title, _row, _small, _dim;

    /// <summary>Записать событие в журнал (вызывается из других систем).</summary>
    public static void Log(string text)
    {
        string day = $"Сутки {DayNightCycle.DayCount + 1}";
        _events.Insert(0, new Event(day, text));
        while (_events.Count > MaxEvents) _events.RemoveAt(_events.Count - 1);
    }

    /// <summary>Количество записанных событий (для DIAG/тестов).</summary>
    public static int EventCount => _events.Count;

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.J) &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen && !AdventureStats.IsOpen)
            IsOpen = !IsOpen;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float w = 560f;
        float h = Mathf.Min(600f, Screen.height - 30f);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x, panel.y + 10f, w, 30f), "ОТНОШЕНИЯ ФРАКЦИЙ", _title);

        float y = panel.y + 52f;

        // Репутация и статус каждой фракции
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), "Репутация и статус:", _row);
        y += 24f;
        foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
        {
            int rep = Reputation.Get(f);
            string status = StatusOf(f, rep);
            GUI.Label(new Rect(panel.x + 40f, y, 220f, 22f), Factions.Russian(f), _row);
            GUI.Label(new Rect(panel.x + 260f, y, 100f, 22f), rep.ToString(), _row);
            GUI.Label(new Rect(panel.x + 360f, y, 180f, 22f), status, _row);
            y += 22f;
        }
        y += 10f;

        // Состояние лагерей
        int camps = BanditCamp.Camps.Count;
        int demoralized = BanditCamp.DemoralizedCount;
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f),
            $"Лагерей: {camps}, деморализовано: {demoralized}", _row);
        y += 26f;

        // Журнал событий
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), "Последние события:", _row);
        y += 24f;
        if (_events.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 40f, y, w - 60f, 22f), "пока ничего не произошло", _small);
            y += 22f;
        }
        foreach (var ev in _events)
        {
            GUI.Label(new Rect(panel.x + 40f, y, w - 60f, 22f), $"{ev.day}: {ev.text}", _small);
            y += 22f;
            if (y > panel.yMax - 30f) break;
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, w, 20f), "J — закрыть", _small);
    }

    private static string StatusOf(Faction f, int rep)
    {
        if (f == Faction.Neutral)
        {
            if (Reputation.GuardsHostile) return "ОХРАНА ВРАЖДЕБНА";
            return rep >= 25 ? "союзники" : "нейтральные";
        }
        if (rep >= 25) return "СОЮЗНИКИ";
        if (rep <= Reputation.NeutralHostileThreshold) return "ВРАЖДЕБНЫ";
        return "нейтральные";
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        _title.normal.textColor = new Color(1f, 0.85f, 0.45f);

        _row = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _row.normal.textColor = new Color(0.92f, 0.91f, 0.86f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13 };
        _small.normal.textColor = new Color(0.78f, 0.76f, 0.7f);

        _dim = new GUIStyle();
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.05f, 0.04f, 0.03f, 0.93f));
        bg.Apply();
        _dim.normal.background = bg;
    }
}