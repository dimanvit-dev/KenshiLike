using UnityEngine;

/// <summary>
/// HUD и управление завершением игры:
///  - подсказка по управлению;
///  - выход: ESC или кнопка в углу;
///  - окончание игры: смерть от волков или падение за пределы мира —
///    экран с кнопками "Заново" (перезапуск процесса) и "Выход".
/// </summary>
public class ControlsHint : MonoBehaviour
{
    private const float DeathY = -25f;

    private GUIStyle _labelStyle, _buttonStyle, _titleStyle, _dimStyle, _subStyle;
    private bool _gameOver;
    private bool _invOpen;
    private bool _paused;
    private bool _helpOpen;   // полный список управления по F1
    private string _deathReason = "";
    private Transform _player;

    /// <summary>Экран окончания игры показан (автосохранение не пишет поверх).</summary>
    public static bool IsGameOver { get; private set; }

    /// <summary>Короткая строка внизу: полный список клавиш — по F1.</summary>
    private static string HintText() =>
        $"F1 — всё управление   |   Tab — снаряжение   |   H — перевязка (бинтов: {Inventory.Get(Healing.BandageItem)})   |   Y — автопилот   |   ESC — пауза";

    // Всплывающее сообщение (например, «бандит слишком силён»)
    private static string _notice = "";
    private static float _noticeUntil;
    private static GUIStyle _noticeStyle;

    public static void Notice(string msg)
    {
        _notice = msg;
        _noticeUntil = Time.realtimeSinceStartup + 2.4f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            _helpOpen = !_helpOpen;

        // ESC — пауза (выход из неё повторным ESC), а не мгновенное закрытие игры
        if (_paused)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(false);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) && !_gameOver)
        {
            SetPaused(true);
            return;
        }

        // Сохранение / загрузка прогресса и панель инвентаря
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveSystem.Save();
            Notice("Прогресс сохранён");
        }
        if (Input.GetKeyDown(KeyCode.F9))
        {
            if (SaveSystem.Load())
                Notice("Прогресс загружен");
            else
                Notice("Сохранение не найдено");
        }
        if (Input.GetKeyDown(KeyCode.Tab))
            _invOpen = !_invOpen;
        else if (_invOpen)
            HandleEquipmentKeys();

        if (_gameOver) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return;

        // Смерть от волков
        var combat = _player.GetComponent<SwordCombat>();
        if (combat != null && combat.Health <= 0f)
        {
            EndGame("Вы погибли в бою");
            return;
        }

        // Падение за пределы мира
        if (_player.position.y < DeathY)
            EndGame("Вы упали в пропасть");
    }

    private void EndGame(string reason)
    {
        _gameOver = true;
        IsGameOver = true;
        _deathReason = reason;

        // Останавливаем игрока под экраном окончания
        var pc = _player.GetComponent<PlayerController>();
        if (pc != null) pc.enabled = false;
        var samurai = _player.GetComponent<Samurai>();
        if (samurai != null) samurai.enabled = false;
        var combat = _player.GetComponent<SwordCombat>();
        if (combat != null) combat.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Restart()
    {
        try
        {
            // Application.dataPath = "<ИмяExe>_Data"; имя exe — то же, но без суффикса "_Data"
            string dir = System.IO.Path.GetDirectoryName(Application.dataPath);
            string baseName = System.IO.Path.GetFileName(Application.dataPath);
            if (baseName.EndsWith("_Data"))
                baseName = baseName.Substring(0, baseName.Length - "_Data".Length);
            string exe = System.IO.Path.Combine(dir, baseName + ".exe");

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = true });
            Debug.Log($"Restart: запускаю {exe}");
        }
        catch (System.Exception e)
        {
            Debug.Log("Restart failed: " + e.Message);
        }
        Application.Quit();
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    private void OnGUI()
    {
        if (_labelStyle == null)
        {
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.LowerLeft
            };
            _labelStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);

            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 16 };

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 54,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            _titleStyle.normal.textColor = Color.white;

            _subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter
            };
            _subStyle.normal.textColor = new Color(1f, 1f, 1f, 0.8f);

            _dimStyle = new GUIStyle();
            _dimStyle.normal.background = MakeTex(1, 1, new Color(0f, 0f, 0f, 0.62f));

            _noticeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.UpperCenter,
                fontStyle = FontStyle.Bold
            };
            _noticeStyle.normal.textColor = new Color(1f, 0.75f, 0.3f);
        }

        if (_paused)
        {
            DrawPauseMenu();
            return;
        }

        if (!_gameOver)
        {
            // Короткая строка-напоминание; полный список — по F1
            GUI.Label(new Rect(16f, Screen.height - 30f, Screen.width - 32f, 24f), HintText(), _labelStyle);

            // Здоровье и счётчик убийств
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var combat = player.GetComponent<SwordCombat>();
                int hp = combat != null ? Mathf.CeilToInt(Mathf.Max(0f, combat.Health)) : 0;
                Color hpColor = hp > 60 ? new Color(0.5f, 0.9f, 0.4f) : (hp > 25 ? new Color(0.95f, 0.8f, 0.3f) : new Color(0.95f, 0.3f, 0.25f));
                var hpStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft };
                hpStyle.normal.textColor = hpColor;
                string auto = AutoPilot.Active ? $"   |   АВТОПИЛОТ: {AutoPilot.Goal}" : "";
                GUI.Label(new Rect(16f, 12f, 860f, 28f),
                    $"Здоровье: {hp}   |   Волков убито: {Wolf.KillCount}   |   Уровень: {GameProgress.PlayerLevel}   |   Бандитов убито: {GameProgress.BanditsKilled}{auto}", hpStyle);

                // Полоска здоровья под строкой: цифры хороши, но глазами быстрее по бару
                float ratio = combat != null ? Mathf.Clamp01(combat.Health / Mathf.Max(1f, combat.MaxHealth)) : 0f;
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(16f, 44f, 244f, 10f), Texture2D.whiteTexture);
                GUI.color = hpColor;
                GUI.DrawTexture(new Rect(18f, 46f, 240f * ratio, 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // Всплывающее сообщение (гейт уровня бандитов и т.п.)
            if (!string.IsNullOrEmpty(_notice) && Time.realtimeSinceStartup < _noticeUntil)
                GUI.Label(new Rect(0f, 64f, Screen.width, 32f), _notice, _noticeStyle);

            // Панель инвентаря и снаряжения (Tab)
            if (_invOpen)
                DrawInventoryPanel();

            // Кнопка выхода
            if (GUI.Button(new Rect(Screen.width - 132f, 12f, 116f, 32f), "Выход (ESC)", _buttonStyle))
                SetPaused(true);
        }
        else
        {
            // Экран окончания игры
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), "", _dimStyle);

            GUI.Label(new Rect(0f, Screen.height * 0.30f, Screen.width, 90f), "ИГРА ОКОНЧЕНА", _titleStyle);
            GUI.Label(new Rect(0f, Screen.height * 0.30f + 95f, Screen.width, 40f), _deathReason, _subStyle);

            float bw = 220f, bh = 48f;
            float cx = Screen.width * 0.5f - bw - 8f;
            float cy = Screen.height * 0.52f;

            if (GUI.Button(new Rect(cx, cy, bw, bh), "Заново", _buttonStyle))
                Restart();
            if (GUI.Button(new Rect(cx + bw + 16f, cy, bw, bh), "Выход", _buttonStyle))
                Application.Quit();
        }

        if (_helpOpen) DrawHelpOverlay();
    }

    private static readonly string[,] HelpRows =
    {
        { "WASD", "движение" },
        { "Shift", "бег" },
        { "Space", "прыжок" },
        { "ПКМ + мышь / Q, E", "вращение камеры" },
        { "Колесо мыши", "зум камеры" },
        { "ЛКМ", "удар мечом (комбо, криты)" },
        { "H", "перевязка бинтом (бинт тратится при завершении)" },
        { "Y", "автопилот-прокачка (герой играет сам)" },
        { "Tab", "инвентарь, снаряжение, статы" },
        { "1..5 / 6..0", "сменить оружие / броню" },
        { "R / T", "следующее оружие / броня" },
        { "F", "торговля рядом с торговцем" },
        { "J", "журнал квестов" },
        { "F5 / F9", "сохранить / загрузить" },
        { "F1", "это окно" },
        { "ESC", "пауза: продолжить / сохранить / выход" },
    };

    /// <summary>Полный список управления по F1: две колонки «клавиша — действие».</summary>
    private void DrawHelpOverlay()
    {
        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperCenter
        };
        titleStyle.normal.textColor = Color.white;

        var keyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperLeft
        };
        keyStyle.normal.textColor = new Color(1f, 0.82f, 0.35f);

        var actStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft };
        actStyle.normal.textColor = new Color(0.93f, 0.93f, 0.90f);

        var footStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperCenter };
        footStyle.normal.textColor = new Color(0.80f, 0.80f, 0.75f);

        const float rowH = 26f;
        float pw = 660f;
        float ph = Mathf.Min(70f + HelpRows.GetLength(0) * rowH, Screen.height - 60f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        GUI.Box(panel, "", _dimStyle);
        GUI.Label(new Rect(panel.x, panel.y + 10f, pw, 30f), "УПРАВЛЕНИЕ", titleStyle);

        float y = panel.y + 46f;
        for (int i = 0; i < HelpRows.GetLength(0); i++)
        {
            GUI.Label(new Rect(panel.x + 26f, y, 220f, rowH), HelpRows[i, 0], keyStyle);
            GUI.Label(new Rect(panel.x + 250f, y, pw - 276f, rowH), HelpRows[i, 1], actStyle);
            y += rowH;
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, pw, 22f), "F1 — закрыть", footStyle);
    }

    /// <summary>Пауза: ESC открывает меню, время останавливается.</summary>
    private void DrawPauseMenu()
    {
        GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), "", _dimStyle);
        GUI.Label(new Rect(0f, Screen.height * 0.28f, Screen.width, 80f), "ПАУЗА", _titleStyle);

        float bw = 240f, bh = 44f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.42f;

        if (GUI.Button(new Rect(x, y, bw, bh), "Продолжить (ESC)", _buttonStyle))
            SetPaused(false);
        if (GUI.Button(new Rect(x, y + bh + 10f, bw, bh), "Сохранить (F5)", _buttonStyle))
            SaveSystem.Save();
        if (GUI.Button(new Rect(x, y + 2f * (bh + 10f), bw, bh), "Выход в Windows", _buttonStyle))
        {
            SaveSystem.Save();
            Application.Quit();
        }

        GUI.Label(new Rect(0f, y + 3f * (bh + 10f) + 10f, Screen.width, 30f),
            "F1 — полный список управления", _subStyle);
    }

    /// <summary>1..5 — оружие, 6..0 — броня, R/T — следующее снаряжение (панель Tab).</summary>
    private void HandleEquipmentKeys()
    {
        for (int i = 0; i < 5; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                EquipWeaponSlot(i);

        for (int i = 0; i < 5; i++)
        {
            KeyCode key = i < 4 ? (KeyCode)((int)KeyCode.Alpha6 + i) : KeyCode.Alpha0;
            if (Input.GetKeyDown(key))
                EquipArmorSlot(i);
        }

        if (Input.GetKeyDown(KeyCode.R) && Equipment.CycleWeapon(1))
            Notice($"Оружие: {Equipment.Weapon.Name}");

        if (Input.GetKeyDown(KeyCode.T) && Equipment.CycleArmor(1))
            Notice($"Броня: {Equipment.Armor.Name}");
    }

    private static void EquipWeaponSlot(int slot)
    {
        if (slot >= Equipment.OwnedWeapons.Count) return;
        string id = Equipment.OwnedWeapons[slot];
        if (!Equipment.EquipWeapon(id)) return;

        var w = Equipment.FindWeapon(id);
        Notice($"Оружие: {w.Name} (урон {w.Damage:0}, задержка {w.Cooldown:0.00} с)");
    }

    private static void EquipArmorSlot(int slot)
    {
        if (slot >= Equipment.OwnedArmors.Count) return;
        string id = Equipment.OwnedArmors[slot];
        if (!Equipment.EquipArmor(id)) return;

        var a = Equipment.FindArmor(id);
        Notice($"Броня: {a.Name} (гасит {a.Reduction * 100f:0}% урона)");
    }

    private struct PanelLine
    {
        public string Text;
        public bool Heading;
        public bool Dim;

        public static PanelLine Head(string text) => new PanelLine { Text = text, Heading = true };
        public static PanelLine Body(string text) => new PanelLine { Text = text };
        public static PanelLine Faint(string text) => new PanelLine { Text = text, Dim = true };
    }

    /// <summary>Панель Tab: экипировка, клавиши слотов, статы и нажитое добро.</summary>
    private void DrawInventoryPanel()
    {
        var lines = new System.Collections.Generic.List<PanelLine>();

        var weapon = Equipment.Weapon;
        var armor = Equipment.Armor;
        float damage = weapon.Damage * Stats.DamageMultiplier;
        float cooldown = Mathf.Max(0.2f, weapon.Cooldown * Stats.CooldownMultiplier * armor.CooldownMul);

        lines.Add(PanelLine.Head("СНАРЯЖЕНИЕ"));
        lines.Add(PanelLine.Body($"Оружие: {weapon.Name} — урон {damage:0}, задержка {cooldown:0.00} с, дальность {weapon.Range:0.0} м"));
        lines.Add(PanelLine.Body($"Броня: {armor.Name} — гасит {armor.Reduction * 100f:0}% урона, задержка удара ×{armor.CooldownMul:0.00}"));

        var slots = new System.Collections.Generic.List<string>();
        for (int i = 0; i < Equipment.OwnedWeapons.Count && i < 5; i++)
        {
            string id = Equipment.OwnedWeapons[i];
            slots.Add($"{i + 1}: {Equipment.WeaponName(id)}{(id == weapon.Id ? " *" : "")}");
        }
        for (int i = 0; i < Equipment.OwnedArmors.Count && i < 5; i++)
        {
            string id = Equipment.OwnedArmors[i];
            string key = i < 4 ? (i + 6).ToString() : "0";
            slots.Add($"{key}: {Equipment.ArmorName(id)}{(id == armor.Id ? " *" : "")}");
        }
        if (slots.Count > 0)
            lines.Add(PanelLine.Faint("Клавиши: " + string.Join("  |  ", slots)));

        lines.Add(PanelLine.Head("СТАТЫ"));
        foreach (Stats.Kind kind in System.Enum.GetValues(typeof(Stats.Kind)))
        {
            int level = Stats.Level(kind);
            lines.Add(Stats.IsMaxed(kind)
                ? PanelLine.Body($"{Stats.Name(kind)}: ур. {level} (максимум)")
                : PanelLine.Body($"{Stats.Name(kind)}: ур. {level} — опыт {Stats.XpOf(kind):0}/{Stats.XpToNext(kind):0}"));
        }

        lines.Add(PanelLine.Head("ДОБЫЧА"));
        int itemCount = 0;
        foreach (var kv in Inventory.Entries)
        {
            lines.Add(PanelLine.Body($"{kv.Key}: {kv.Value}"));
            itemCount++;
        }
        if (itemCount == 0)
            lines.Add(PanelLine.Faint("Пусто: убейте волка или бандита"));

        int headings = 0;
        foreach (var line in lines) if (line.Heading) headings++;

        const float lineHeight = 22f;
        float pw = 560f;
        float ph = Mathf.Min(30f + lines.Count * lineHeight + headings * 6f, Screen.height - 120f);
        var px = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
        GUI.Box(px, "", _dimStyle);

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 19,
            alignment = TextAnchor.UpperCenter,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(px.x, px.y + 6f, pw, 26f), "Инвентарь и снаряжение (Tab — закрыть)", titleStyle);

        var bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft };
        bodyStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);

        var headStyle = new GUIStyle(bodyStyle) { fontSize = 14, fontStyle = FontStyle.Bold };
        headStyle.normal.textColor = new Color(1f, 0.80f, 0.35f);

        var faintStyle = new GUIStyle(bodyStyle) { fontSize = 13 };
        faintStyle.normal.textColor = new Color(0.72f, 0.72f, 0.70f);

        float ly = px.y + 34f;
        foreach (var line in lines)
        {
            if (line.Heading) ly += 6f;
            var style = line.Heading ? headStyle : (line.Dim ? faintStyle : bodyStyle);
            GUI.Label(new Rect(px.x + 16f, ly, pw - 32f, lineHeight), line.Text, style);
            ly += lineHeight;
            if (ly > px.yMax - 18f) break;
        }
    }

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}