using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Статистика приключения (Agent A): клавиша **P** открывает сводку — сколько суток
/// герой провёл в пустоши, сколько прошёл, кого убил, как одет и с кем дружит.
/// Сутки считаются по переходам `DayNightCycle.TimeOfDay` через полночь, путь — по
/// горизонтальному смещению. Всё это хранится в `save.json`.
/// </summary>
public class AdventureStats : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    /// <summary>Сколько игровых суток пережил герой (для HUD и сохранения).</summary>
    public static int Days { get; private set; }

    /// <summary>Сколько метров пройдено (для сохранения и панели).</summary>
    public static float Travelled { get; private set; }

    /// <summary>Время в игре в секундах (без пауз).</summary>
    public static float Playtime { get; private set; }

    /// <summary>T-320: максимальный достигнутый тир опасности зоны и счётчики посещений T1..T5.</summary>
    public static int MaxTier { get; private set; } = 1;
    private static readonly int[] ZoneVisits = new int[6];
    private int _lastTier = 1;

    // M40 (HB18, T-360): статистика риска — нокауты, потерянное/застрахованное золото, посещения красных зон, лучший streak
    public static int Knockouts { get; private set; }
    public static int GoldLostToRisk { get; private set; }
    public static int GoldInsured { get; private set; }
    public static int RedZoneVisits { get; private set; }
    public static int BestRiskStreak { get; private set; }

    // M40 (HB22, T-380): статистика забегов подземелий — число, победы/провалы, лучшее время, рекордная награда
    public static int DungeonRuns { get; private set; }
    public static int DungeonWins { get; private set; }
    public static int DungeonLosses { get; private set; }
    public static float BestDungeonTime { get; private set; }
    public static int BestDungeonReward { get; private set; }

    public static void RegisterDungeonRun(bool cleared, float time, int reward)
    {
        DungeonRuns++;
        if (cleared)
        {
            DungeonWins++;
            if (BestDungeonTime <= 0f || time < BestDungeonTime) BestDungeonTime = time;
            if (reward > BestDungeonReward) BestDungeonReward = reward;
        }
        else DungeonLosses++;
    }

    public static void ResetDungeonStatsForNewGame()
    {
        DungeonRuns = 0;
        DungeonWins = 0;
        DungeonLosses = 0;
        BestDungeonTime = 0f;
        BestDungeonReward = 0;
    }

    public static void RestoreDungeonStats(int runs, int wins, int losses, float bestTime, int bestReward)
    {
        DungeonRuns = Mathf.Max(0, runs);
        DungeonWins = Mathf.Max(0, wins);
        DungeonLosses = Mathf.Max(0, losses);
        BestDungeonTime = Mathf.Max(0f, bestTime);
        BestDungeonReward = Mathf.Max(0, bestReward);
    }

    public static void RegisterKnockout(int goldLost)
    {
        Knockouts++;
        GoldLostToRisk += Mathf.Max(0, goldLost);
    }

    public static void RegisterInsurancePayout(int goldReceived)
    {
        GoldInsured += Mathf.Max(0, goldReceived);
    }

    public static void RegisterRedZoneVisit()
    {
        RedZoneVisits++;
    }

    public static void RegisterRiskStreak(int streak)
    {
        if (streak > BestRiskStreak) BestRiskStreak = streak;
    }

    public static void ResetRiskStatsForNewGame()
    {
        Knockouts = 0;
        GoldLostToRisk = 0;
        GoldInsured = 0;
        RedZoneVisits = 0;
        BestRiskStreak = 0;
    }

    /// <summary>M40 (HB18, T-360): восстановление статистики риска из save.json.</summary>
    public static void RestoreRiskStats(int knockouts, int goldLost, int goldInsured, int redZoneVisits, int bestStreak)
    {
        Knockouts = Mathf.Max(0, knockouts);
        GoldLostToRisk = Mathf.Max(0, goldLost);
        GoldInsured = Mathf.Max(0, goldInsured);
        RedZoneVisits = Mathf.Max(0, redZoneVisits);
        BestRiskStreak = Mathf.Max(0, bestStreak);
    }

    public static List<SaveEntry> ZoneVisitsSnapshot()
    {
        var list = new List<SaveEntry>();
        for (int t = 1; t <= 5; t++)
            if (ZoneVisits[t] > 0) list.Add(new SaveEntry { key = "zv:" + t, value = ZoneVisits[t] });
        return list;
    }

    public static void RestoreZones(int maxTier, System.Collections.Generic.List<SaveEntry> visits)
    {
        MaxTier = Mathf.Clamp(maxTier, 1, ZoneDanger.MaxTier);
        for (int t = 0; t < ZoneVisits.Length; t++) ZoneVisits[t] = 0;
        if (visits != null)
            foreach (var e in visits)
                if (e != null && e.key != null && e.key.StartsWith("zv:"))
                {
                    int t; if (int.TryParse(e.key.Substring(3), out t) && t >= 1 && t <= 5)
                        ZoneVisits[t] = Mathf.Max(0, e.value);
                }
    }

    public static void ResetZonesForNewGame()
    {
        MaxTier = 1;
        for (int t = 0; t < ZoneVisits.Length; t++) ZoneVisits[t] = 0;
    }

    private Vector3 _lastPos;
    private float _lastTimeOfDay = 8f;
    private DayNightCycle _clock;
    private GUIStyle _title, _row, _small, _dim;

    private void Awake()
    {
        _lastPos = transform.position;
    }

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }

        if (_clock == null) _clock = FindObjectOfType<DayNightCycle>();

        // Путь: только горизонталь и только «честные» шаги — телепорт/загрузка не считаются
        Vector3 pos = transform.position;
        Vector3 delta = pos - _lastPos;
        delta.y = 0f;
        if (delta.magnitude < 2f) Travelled += delta.magnitude;
        _lastPos = pos;

        Playtime += Time.deltaTime;

        // T-320: тир зоны и счётчики посещений
        int tierNow = ZoneDanger.TierAt(pos.x, pos.z);
        if (tierNow > MaxTier) MaxTier = tierNow;
        if (tierNow != _lastTier) { _lastTier = tierNow; if (tierNow >= 1 && tierNow <= 5) ZoneVisits[tierNow]++; }

        // Сутки: полночь = переход через 24 -> 0
        if (_clock != null)
        {
            float now = _clock.TimeOfDay;
            if (now < _lastTimeOfDay - 12f) Days++;
            _lastTimeOfDay = now;
        }

        if (Input.GetKeyDown(KeyCode.P) &&
            !InventoryUI.IsOpen && !CraftingUI.IsOpen && !BigMapUI.IsOpen &&
            !DialogueSystem.IsOpen && !QuestEditor.IsOpen)
            IsOpen = !IsOpen;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float w = 520f;
        float h = Mathf.Min(580f, Screen.height - 30f);
        var panel = new Rect(Screen.width * 0.5f - w * 0.5f, Screen.height * 0.5f - h * 0.5f, w, h);

        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x, panel.y + 10f, w, 30f), "ПУТЕШЕСТВИЕ", _title);

        float y = panel.y + 52f;
        Row(ref y, panel, "Сутки в пустоши", $"{Days + 1}-е сутки");
        Row(ref y, panel, "Время суток", _clock != null ? $"{_clock.TimeOfDay:00}:00" : "?");
        Row(ref y, panel, "Пройдено", $"{Travelled / 1000f:0.00} км");
        Row(ref y, panel, "В игре", $"{Mathf.FloorToInt(Playtime / 60f)} мин");
        Row(ref y, panel, "Макс. опасность зоны", $"{ZoneDanger.ShortName(MaxTier)} · {ZoneDanger.Name(MaxTier)}");
        string visits = "";
        for (int t = 1; t <= 5; t++) if (ZoneVisits[t] > 0) visits += $"T{t}:{ZoneVisits[t]}  ";
        Row(ref y, panel, "Посещения зон", string.IsNullOrEmpty(visits) ? "—" : visits.Trim());
        // M40 (HB18, T-360): статистика риска
        Row(ref y, panel, "Нокауты", Knockouts.ToString());
        Row(ref y, panel, "Золото потеряно от риска", GoldLostToRisk.ToString());
        Row(ref y, panel, "Золото застраховано", GoldInsured.ToString());
        Row(ref y, panel, "Посещения красных зон", RedZoneVisits.ToString());
        Row(ref y, panel, "Лучший риск-streak", BestRiskStreak.ToString());
        // M40 (HB22, T-380): статистика забегов подземелий
        Row(ref y, panel, "Забегов подземелий", DungeonRuns.ToString());
        Row(ref y, panel, "Побед / провалов", $"{DungeonWins} / {DungeonLosses}");
        Row(ref y, panel, "Лучшее время", BestDungeonTime > 0 ? $"{BestDungeonTime:0} с" : "—");
        Row(ref y, panel, "Рекордная награда", BestDungeonReward > 0 ? BestDungeonReward.ToString() : "—");
        y += 6f;

        Row(ref y, panel, "Убито бандитов", GameProgress.BanditsKilled.ToString());
        Row(ref y, panel, "Убито волков", Wolf.KillCount.ToString());
        Row(ref y, panel, "Уничтожено роботов", Robot.KillCount.ToString());
        Row(ref y, panel, "Страж руин", GameProgress.BossKilled ? "побеждён" : "ещё нет");
        y += 6f;

        Row(ref y, panel, "Уровень", $"{GameProgress.PlayerLevel} (опыт {GameProgress.Xp}/{GameProgress.XpForNext})");
        Row(ref y, panel, "Здоровье", $"{Mathf.CeilToInt(GetHealth())} / {Mathf.CeilToInt(GetMaxHealth())}");
        Row(ref y, panel, "Сытость", $"{Hunger.Value:0} / 100");
        Row(ref y, panel, "Раны", Wounds.AnyWound ? Wounds.StatusText : "нет");
        y += 6f;

        Row(ref y, panel, "Оружие", $"{Equipment.Weapon.Name} · {Equipment.WeaponDurability * 100f:0}%");
        Row(ref y, panel, "Броня", $"{Equipment.Armor.Name} · {Equipment.ArmorDurability * 100f:0}%");
        Row(ref y, panel, "Золото", Inventory.Get("золото").ToString());
        Row(ref y, panel, "Отряд", $"{Companion.AliveCount} / 2");
        y += 6f;

        foreach (Faction f in System.Enum.GetValues(typeof(Faction)))
            Row(ref y, panel, $"Репутация: {Factions.Russian(f)}", Reputation.Get(f).ToString());
        y += 6f;

        // T-013: дух фракций (мораль и паника)
        Row(ref y, panel, "Дух врагов", Morale.StatusText);

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, w, 20f), "P — закрыть", _small);
    }

    private float GetHealth()
    {
        var combat = GetComponent<SwordCombat>();
        return combat != null ? combat.Health : 0f;
    }

    private float GetMaxHealth()
    {
        var combat = GetComponent<SwordCombat>();
        return combat != null ? combat.MaxHealth : 0f;
    }

    private void Row(ref float y, Rect panel, string label, string value)
    {
        GUI.Label(new Rect(panel.x + 22f, y, 300f, 22f), label, _row);
        GUI.Label(new Rect(panel.x + 300f, y, panel.width - 330f, 22f), value, _row);
        y += 22f;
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

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        _small.normal.textColor = new Color(0.78f, 0.76f, 0.7f);

        _dim = new GUIStyle();
        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0.05f, 0.04f, 0.03f, 0.93f));
        bg.Apply();
        _dim.normal.background = bg;
    }

    /// <summary>Загрузка из сохранения.</summary>
    public static void Restore(int days, float travelled, float playtime, Vector3 playerPos)
    {
        Days = Mathf.Max(0, days);
        Travelled = Mathf.Max(0f, travelled);
        Playtime = Mathf.Max(0f, playtime);
        var self = FindObjectOfType<AdventureStats>();
        if (self != null) self._lastPos = playerPos;
    }
}
