using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-019: Событийный рассказчик — наблюдатель темпа пустошей. Клавиша **I** открывает ленту:
/// настроение рассказчика (Передышка / Спокойно / Напряжение), шкала напряжения, прогноз
/// ожидаемого события (волки / бандиты / буря / караван) по уровню и богатству героя и
/// последние события (убийства, бури, ночные стаи, засады).
/// Наблюдатель: только читает состояние существующих систем (GameProgress, NightWatch,
/// DayNightCycle, Inventory) — чужие таймеры не трогает. Напряжение растёт от событий
/// (убийства +2, буря +15, ночные волки +8) и медленно угасает — так чередуются
/// напряжение и передышка. Прогноз зависит от уровня (бандиты) и золота (бандиты/караваны).
/// </summary>
public class StoryTeller : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private struct Entry
    {
        public string day;
        public string text;
        public Entry(string day, string text) { this.day = day; this.text = text; }
    }

    private static readonly List<Entry> _events = new List<Entry>();
    private const int MaxEvents = 20;

    // Напряжение 0..100: растёт от событий, угасает со временем
    private static float _tension;
    private static float _peakTension; // T-019: пик напряжения за сессию (для тестов/DIAG)

    // Состояние поллинга (дельты счётчиков)
    private int _lastBanditsKilled, _lastWolfKills, _lastRobotKills, _lastNightWolves;
    private bool _lastStorm;
    private float _pollT, _forecastT;
    private static string _forecast = "—";

    private GUIStyle _title, _row, _small, _dim, _mood;

    /// <summary>Шкала напряжения 0..100 (для DIAG/тестов).</summary>
    public static float Tension => _tension;
    /// <summary>Пик напряжения за сессию (для тестов: текущее затухает, пик нет).</summary>
    public static float PeakTension => _peakTension;
    /// <summary>Число записей ленты (для DIAG/тестов).</summary>
    public static int EventCount => _events.Count;
    /// <summary>Настроение рассказчика: Передышка / Спокойно / Напряжение.</summary>
    public static string Mood => _tension < 25f ? "Передышка" : (_tension < 60f ? "Спокойно" : "Напряжение");
    /// <summary>Прогноз рассказчика: ожидаемое событие по уровню и богатству героя.</summary>
    public static string Forecast => _forecast;

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.I) &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen && !AdventureStats.IsOpen &&
            !FactionJournal.IsOpen && !SquadScreen.IsOpen)
            IsOpen = !IsOpen;

        // Напряжение угасает: ~1.5 в секунду (напряжение 60 → передышка за ~23 с)
        _tension = Mathf.Max(0f, _tension - 1.5f * Time.deltaTime);

        _pollT -= Time.deltaTime;
        if (_pollT <= 0f)
        {
            _pollT = 1f;
            PollEvents();
        }

        _forecastT -= Time.deltaTime;
        if (_forecastT <= 0f)
        {
            _forecastT = 30f;
            _forecast = ComputeForecast();
        }
    }

    /// <summary>Поллинг состояния существующих систем: дельты счётчиков → напряжение и лента.</summary>
    private void PollEvents()
    {
        int bandits = GameProgress.BanditsKilled;
        int wolves = Wolf.KillCount;
        int robots = Robot.KillCount;
        int nightWolves = NightWatch.NightWolfCount;
        bool storm = DayNightCycle.IsStormNow;

        if (bandits > _lastBanditsKilled)
        {
            int d = bandits - _lastBanditsKilled;
            AddTension(2f * d);
            Log($"Бой: бандитов убито {bandits} (напряжение +{2f * d:0})");
        }
        _lastBanditsKilled = bandits;

        if (wolves > _lastWolfKills)
        {
            int d = wolves - _lastWolfKills;
            AddTension(2f * d);
            Log($"Охота: волков убито {wolves}");
        }
        _lastWolfKills = wolves;

        if (robots > _lastRobotKills)
        {
            int d = robots - _lastRobotKills;
            AddTension(2f * d);
            Log($"Технологии: роботов уничтожено {robots}");
        }
        _lastRobotKills = robots;

        if (nightWolves > _lastNightWolves)
        {
            int d = nightWolves - _lastNightWolves;
            AddTension(8f * d);
            Log($"Ночь: ночная стая подходит (волков {nightWolves})");
        }
        _lastNightWolves = nightWolves;

        if (storm && !_lastStorm)
        {
            AddTension(15f);
            Log("Пыльная буря: видимость падает, обнаружение ×0.6");
        }
        _lastStorm = storm;
    }

    private static void AddTension(float amount)
    {
        _tension = Mathf.Clamp(_tension + amount, 0f, 100f);
        if (_tension > _peakTension) _peakTension = _tension;
    }

    /// <summary>T-022: внешние системы (караван-визитёр) пишут новости в ленту без напряжения.</summary>
    public static void ReportNews(string text) => Log(text);

    private static void Log(string text)
    {
        string day = $"Сутки {DayNightCycle.DayCount + 1}";
        _events.Insert(0, new Entry(day, text));
        while (_events.Count > MaxEvents) _events.RemoveAt(_events.Count - 1);
        Debug.Log($"[StoryTeller] {text} (напряжение {_tension:0})");
    }

    /// <summary>
    /// Прогноз рассказчика: веса событий зависят от уровня героя (бандиты чаще с ростом
    /// уровня) и богатства (золото → бандиты и караваны). Возвращает самое тяжёлое событие.
    /// </summary>
    private static string ComputeForecast()
    {
        int level = GameProgress.PlayerLevel;
        int gold = Inventory.Get("золото");

        float wBandits = 1f + level * 0.15f + gold / 300f;
        float wWolves = 1f + (DayNightCycle.IsNight ? 0.8f : 0f) + level * 0.05f;
        float wStorm = 1f;
        float wCaravan = 0.6f + gold / 500f;

        if (wBandits >= wWolves && wBandits >= wStorm && wBandits >= wCaravan)
            return "бандиты (ваш уровень и золото привлекли внимание)";
        if (wWolves >= wStorm && wWolves >= wCaravan)
            return "волки (ночь и пустоши манят стаю)";
        if (wStorm >= wCaravan)
            return "буря (пыль скрывает и тех, кто гонится, и тех, кто бежит)";
        return "караван (торговый путь близ)";
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float w = 560f;
        float h = Mathf.Min(560f, Screen.height - 30f);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x, panel.y + 10f, w, 30f), "СОБЫТИЙНЫЙ РАССКАЗЧИК", _title);

        float y = panel.y + 52f;

        // Настроение и напряжение
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), $"Настроение: {Mood}   (напряжение {_tension:0}/100)", _mood);
        y += 26f;
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f), $"Рассказчик ждёт: {_forecast}", _row);
        y += 26f;
        GUI.Label(new Rect(panel.x + 22f, y, w - 44f, 22f),
            $"Уровень героя: {GameProgress.PlayerLevel}, золото: {Inventory.Get("золото")}", _small);
        y += 30f;

        // Лента событий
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

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, w, 20f), "I — закрыть", _small);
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

        _mood = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
        _mood.normal.textColor = new Color(1f, 0.6f, 0.35f);

        _dim = new GUIStyle();
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.05f, 0.04f, 0.03f, 0.93f));
        bg.Apply();
        _dim.normal.background = bg;
    }
}