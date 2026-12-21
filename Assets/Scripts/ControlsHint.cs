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
    private bool _paused;
    private int _pauseTab;    // 0 — игра, 1 — видео (M23)
    private bool _helpOpen;   // полный список управления по F1
    private string _deathReason = "";
    private Transform _player;
    private float _fps = 60f;
    private bool _sneakTipShown;

    /// <summary>Экран окончания игры показан (автосохранение не пишет поверх).</summary>
    public static bool IsGameOver { get; private set; }

    /// <summary>Короткая строка внизу: полный список клавиш — по F1.</summary>
    private static string HintText() =>
        $"F1 — всё управление   |   Tab — снаряжение   |   K — крафт   |   H — перевязка (бинтов: {Inventory.Get(Healing.BandageItem)})   |   B — еда (сытость {Hunger.Value:0})   |   C — блок · X — сильный удар · V — уклонение   |   M — мини-карта   |   N — карта   |   Y — автопилот   |   ESC — пауза";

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
        _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.08f);

        if (MainMenu.IsOpen) return;   // пока открыто стартовое меню, HUD не реагирует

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

        if (Input.GetKeyDown(KeyCode.F3))
        {
            Settings.SetShowFps(!Settings.ShowFps);
            Notice(Settings.ShowFps ? "Счётчик кадров: вкл" : "Счётчик кадров: выкл");
        }

        // Сохранение / загрузка прогресса и панель инвентаря.
        // F5/F9 всегда работают с быстрым слотом 1, остальные слоты — в меню паузы.
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveSystem.SaveTo(1);
            Notice("Прогресс сохранён (слот 1)");
        }
        if (Input.GetKeyDown(KeyCode.F9))
        {
            if (SaveSystem.LoadFrom(1))
                Notice("Прогресс загружен (слот 1)");
            else
                Notice("Сохранение не найдено");
        }

        if (_gameOver) return;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }
        if (_player == null) return;

        // M24: первая подсказка о скрытности (Ctrl)
        if (Stealth.IsSneaking && !_sneakTipShown)
        {
            _sneakTipShown = true;
            Notice("Скрытность: враги замечают вблизи; удар в спину ×2.2");
        }

        // Смерть от волков и бандитов: сначала нокаут (Knockout), потом уже конец игры
        var combat = _player.GetComponent<SwordCombat>();
        if (combat != null && combat.Health <= 0f && !Knockout.IsDowned)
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
        AppRestart.Restart();
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        Time.timeScale = paused ? 0f : 1f;
    }

    private void OnGUI()
    {
        if (MainMenu.IsOpen) return;   // стартовое меню рисует только себя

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
            // Нокаут: затемнение и «вы без сознания», HUD прячем
            if (Knockout.IsDowned)
            {
                GUI.color = new Color(0.22f, 0.01f, 0.01f, 0.62f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;

                GUI.Label(new Rect(0f, Screen.height * 0.34f, Screen.width, 60f), "ВЫ БЕЗ СОЗНАНИЯ", _titleStyle);
                GUI.Label(new Rect(0f, Screen.height * 0.34f + 56f, Screen.width, 28f),
                    "мародёры уже рядом...", _subStyle);

                float bw2 = 260f, bh2 = 10f;
                float bx = Screen.width * 0.5f - bw2 * 0.5f;
                float by = Screen.height * 0.34f + 96f;
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.8f);
                GUI.DrawTexture(new Rect(bx, by, bw2, bh2), Texture2D.whiteTexture);
                GUI.color = new Color(0.85f, 0.35f, 0.3f);
                GUI.DrawTexture(new Rect(bx + 1f, by + 1f, (bw2 - 2f) * Knockout.Progress, bh2 - 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                return;
            }

            // Короткая строка-напоминание; полный список — по F1
            if (Settings.ShowHints)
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
                GUI.Label(new Rect(16f, 12f, 1080f, 28f),
                    $"Здоровье: {hp}   |   Сытость: {Hunger.Value:0}   |   Тепло: {Temperature.Warmth:0}   |   Настроение: {HeroMood.Mood:0}   |   Волков убито: {Wolf.KillCount}   |   Уровень: {GameProgress.PlayerLevel} (опыт: {GameProgress.Xp}/{GameProgress.XpForNext})   |   Бандитов: {GameProgress.BanditsKilled}   |   Роботов: {Robot.KillCount}   |   Спутники: {Companion.AliveCount}/2{auto}", hpStyle);

                // Полоска здоровья под строкой: цифры хороши, но глазами быстрее по бару
                float ratio = combat != null ? Mathf.Clamp01(combat.Health / Mathf.Max(1f, combat.MaxHealth)) : 0f;
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(16f, 44f, 244f, 10f), Texture2D.whiteTexture);
                GUI.color = hpColor;
                GUI.DrawTexture(new Rect(18f, 46f, 240f * ratio, 6f), Texture2D.whiteTexture);

                // Сытость: тонкая полоска правее здоровья (жёлтая → оранжевая → красная)
                float food = Mathf.Clamp01(Hunger.Value / Hunger.Max);
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(268f, 44f, 124f, 10f), Texture2D.whiteTexture);
                GUI.color = food > 0.55f ? new Color(0.85f, 0.78f, 0.35f)
                          : food > 0.25f ? new Color(0.92f, 0.6f, 0.25f)
                          : new Color(0.9f, 0.25f, 0.2f);
                GUI.DrawTexture(new Rect(270f, 46f, 120f * food, 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                // M30: полоска опыта уровня (классический набор очков опыта) правее сытости
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(404f, 44f, 180f, 10f), Texture2D.whiteTexture);
                GUI.color = new Color(0.55f, 0.55f, 0.95f);
                GUI.DrawTexture(new Rect(406f, 46f, 176f * GameProgress.XpProgress, 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                // T-020: полоска настроения правее опыта (зелёная → жёлтая → красная)
                float mood = Mathf.Clamp01(HeroMood.Mood / 100f);
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(596f, 44f, 124f, 10f), Texture2D.whiteTexture);
                GUI.color = mood > 0.55f ? new Color(0.4f, 0.85f, 0.4f)
                          : mood > 0.25f ? new Color(0.9f, 0.75f, 0.3f)
                          : new Color(0.9f, 0.3f, 0.25f);
                GUI.DrawTexture(new Rect(598f, 46f, 120f * mood, 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;

                // Раны: перебитая конечность висит строкой под полосками, пока не заживёт
                string wounds = Wounds.StatusText;
                if (wounds.Length > 0)
                {
                    var woundStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft, fontSize = 14 };
                    woundStyle.normal.textColor = Wounds.LegSeverity == 2 || Wounds.ArmSeverity == 2
                        ? new Color(0.95f, 0.45f, 0.35f)
                        : new Color(0.95f, 0.78f, 0.35f);
                    GUI.Label(new Rect(16f, 58f, 900f, 22f), wounds, woundStyle);
                }

                // T-020: срывы настроения (паника/ярость/отчаяние) — строка под ранами
                string moodStatus = HeroMood.StatusText;
                if (moodStatus.Length > 0)
                {
                    var moodStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft, fontSize = 14, fontStyle = FontStyle.Bold };
                    moodStyle.normal.textColor = new Color(0.95f, 0.35f, 0.3f);
                    GUI.Label(new Rect(16f, 74f, 900f, 22f), moodStatus, moodStyle);
                }

                // T-021: простуда/обморожение — строка под срывами
                string tempStatus = Temperature.StatusText;
                if (tempStatus.Length > 0)
                {
                    var tempStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft, fontSize = 14, fontStyle = FontStyle.Bold };
                    tempStyle.normal.textColor = new Color(0.45f, 0.7f, 0.95f);
                    GUI.Label(new Rect(16f, 90f, 900f, 22f), tempStatus, tempStyle);
                }

                // Метка с большой карты: куда идти и сколько осталось
                string waypoint = Waypoint.HudText;
                if (waypoint.Length > 0)
                {
                    var wpStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft, fontSize = 14 };
                    wpStyle.normal.textColor = new Color(0.95f, 0.55f, 0.4f);
                    GUI.Label(new Rect(16f, 74f, 900f, 22f), waypoint, wpStyle);
                }
            }

            // M24: индикатор скрытности над нижней подсказкой
            string sneak = Stealth.HudText;
            if (sneak.Length > 0)
            {
                var sneakStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.LowerLeft, fontSize = 15 };
                sneakStyle.normal.textColor = new Color(0.55f, 0.85f, 0.95f);
                GUI.Label(new Rect(16f, Screen.height - 62f, 700f, 24f), sneak, sneakStyle);
            }

            // Всплывающее сообщение (гейт уровня бандитов и т.п.)
            if (!string.IsNullOrEmpty(_notice) && Time.realtimeSinceStartup < _noticeUntil)
                GUI.Label(new Rect(0f, 100f, Screen.width, 32f), _notice, _noticeStyle);


            if (Settings.ShowFps)
            {
                var fpsStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleRight };
                GUI.Label(new Rect(Screen.width - 230f, Screen.height - 56f, 214f, 22f), $"FPS: {_fps:0}", fpsStyle);
            }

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
        { "X", "сильный удар: медленнее, но в 1.8 раза больнее" },
        { "V", "уклонение-рывок с неуязвимостью (0.32 с), перезарядка 1.1 с" },
        { "C (удерживать)", "блок; первые 0.28 с — парирование (урон 0, враг оглушён)" },
        { "Ctrl (удерживать)", "красться: вдвое медленнее, враги замечают с 3–6 м, удар в спину ×2.2" },
        { "H", "перевязка бинтом (бинт тратится при завершении)" },
        { "B", "съесть паёк (сушёное мясо / хлеб) — сытость в HUD" },
        { "P", "статистика приключения: сутки, путь, убийства, репутация" },
        { "Y", "автопилот-прокачка (герой играет сам)" },
        { "Tab", "инвентарь, снаряжение, статы" },
        { "K", "крафт: оружие, броня, бинты" },
        { "1..5 / 6..0", "сменить оружие / броню" },
        { "R / T", "следующее оружие / броня" },
        { "F", "торговля рядом с торговцем" },
        { "J", "журнал квестов" },
        { "O", "экран отряда: роли спутников, статы, раны (T-018)" },
        { "I", "лента событий рассказчика: напряжение и прогнозы (T-019)" },
        { "E", "разговор с NPC: взять или сдать поручение" },
        { "F2", "редактор квестов и диалогов" },
        { "F5 / F9", "сохранить / загрузить" },
        { "M", "мини-карта: биомы, враги, лагеря" },
        { "N", "большая карта мира (900 м): ЛКМ — метка, ПКМ — снять" },
        { "F1", "это окно" },
        { "F3", "счётчик кадров вкл/выкл" },
        { "ESC", "пауза: продолжить / настройки игры и видео (разрешение, экран, качество) / выход" },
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
        GUI.Label(new Rect(0f, Screen.height * 0.03f, Screen.width, 80f), "ПАУЗА", _titleStyle);

        float bw = 240f, bh = 40f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.13f;

        if (GUI.Button(new Rect(x, y, bw, bh), "Продолжить (ESC)", _buttonStyle))
            SetPaused(false);
        if (GUI.Button(new Rect(x, y + bh + 6f, bw, bh), "Новая игра", _buttonStyle))
        {
            SaveSystem.Delete();
            AppRestart.Restart("-newgame");
        }
        if (GUI.Button(new Rect(x, y + 2f * (bh + 6f), bw, bh), "Выход в Windows", _buttonStyle))
        {
            SaveSystem.SaveTo(1);
            Application.Quit();
        }

        // Вкладки: «Игра» (сохранения, звук, мышь) и «Видео» (разрешение, экран, качество)
        float tabsY = y + 3f * (bh + 6f) + 2f;
        float half = (bw - 8f) * 0.5f;
        if (GUI.Button(new Rect(x, tabsY, half, 28f), _pauseTab == 0 ? "● Игра" : "Игра", _buttonStyle))
            _pauseTab = 0;
        if (GUI.Button(new Rect(x + half + 8f, tabsY, half, 28f), _pauseTab == 1 ? "● Видео" : "Видео", _buttonStyle))
            _pauseTab = 1;

        float contentY = tabsY + 36f;
        if (_pauseTab == 0)
        {
            contentY = DrawSlotsBlock(x, contentY, bw);
            DrawSettingsBlock(x, contentY, bw);
        }
        else
        {
            DrawVideoBlock(x, contentY, bw);
        }

        GUI.Label(new Rect(0f, Screen.height - 40f, Screen.width, 24f),
            "F1 — полный список управления   |   F5/F9 — быстрый слот 1", _subStyle);
    }

    /// <summary>Видеонастройки (M23): разрешение, режим экрана, качество, сглаживание, VSync, тени, дальность.</summary>
    private void DrawVideoBlock(float x, float y, float w)
    {
        Settings.Load();

        // Видео-строки шире основной колонки: длинные подписи не должны обрезаться
        const float vw = 340f;
        float vx = Screen.width * 0.5f - vw * 0.5f;
        w = vw;
        x = vx;

        var small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        small.normal.textColor = new Color(0.85f, 0.83f, 0.75f);

        // Разрешение: ◀ 1280×720 ▶
        var res = Settings.CurrentResolution;
        GUI.Label(new Rect(x, y, w, 18f), $"Разрешение: {res.x}×{res.y}", small);
        y += 20f;

        int idx = Settings.Resolutions.FindIndex(r => r.x == res.x && r.y == res.y);
        if (idx < 0) idx = 0;

        if (GUI.Button(new Rect(x, y, 30f, 24f), "◀", _buttonStyle))
        {
            int next = (idx - 1 + Settings.Resolutions.Count) % Settings.Resolutions.Count;
            var r = Settings.Resolutions[next];
            Settings.SetResolution(r.x, r.y);
        }
        if (GUI.Button(new Rect(x + w - 30f, y, 30f, 24f), "▶", _buttonStyle))
        {
            int next = (idx + 1) % Settings.Resolutions.Count;
            var r = Settings.Resolutions[next];
            Settings.SetResolution(r.x, r.y);
        }
        GUI.Label(new Rect(x + 34f, y, w - 68f, 24f),
            $"{res.x} × {res.y}   ({idx + 1}/{Settings.Resolutions.Count})", small);

        y += 30f;
        string modeName = Settings.ScreenMode == 0 ? "окно"
                        : Settings.ScreenMode == 1 ? "полноэкранное окно" : "полный экран";
        if (GUI.Button(new Rect(x, y, w, 24f), $"Экран: {modeName}", _buttonStyle))
            Settings.SetScreenMode((Settings.ScreenMode + 1) % 3);

        y += 28f;
        string qualityName = Settings.QualityLevel == 0 ? "низкое"
                           : Settings.QualityLevel == 1 ? "среднее" : "высокое";
        if (GUI.Button(new Rect(x, y, w, 24f), $"Качество: {qualityName}", _buttonStyle))
            Settings.SetQualityLevel((Settings.QualityLevel + 1) % 3);

        y += 28f;
        string aaName = Settings.AntiAliasing <= 0 ? "выкл"
                      : (Settings.AntiAliasing <= 2 ? "2×" : "4×");
        if (GUI.Button(new Rect(x, y, w, 24f), $"Сглаживание: {aaName}", _buttonStyle))
            Settings.SetAntiAliasing(Settings.AntiAliasing <= 0 ? 2 : (Settings.AntiAliasing <= 2 ? 4 : 0));

        y += 28f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"VSync: {(Settings.VSync ? "вкл" : "выкл")}", _buttonStyle))
            Settings.SetVSync(!Settings.VSync);

        y += 28f;
        string shadowName = Settings.ShadowMode == 0 ? "выкл" : (Settings.ShadowMode == 1 ? "мягкие" : "жёсткие");
        if (GUI.Button(new Rect(x, y, w, 24f), $"Тени: {shadowName}", _buttonStyle))
            Settings.SetShadowMode((Settings.ShadowMode + 1) % 3);

        y += 28f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"Дальность: {Settings.ViewDistance:0} м", _buttonStyle))
            Settings.SetViewDistance(Settings.ViewDistance >= 800f ? 300f
                                    : (Settings.ViewDistance >= 500f ? 900f : 600f));

        y += 30f;
        if (GUI.Button(new Rect(x, y, w, 28f), "Сбросить видео", _buttonStyle))
            Settings.ResetVideo();
    }

    /// <summary>Три слота сохранений: сохранить/загрузить кнопками, F5/F9 — слот 1.</summary>
    private float DrawSlotsBlock(float x, float y, float w)
    {
        var small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        small.normal.textColor = new Color(0.85f, 0.83f, 0.75f);

        GUI.Label(new Rect(x, y, w, 18f), "Сохранения", small);
        y += 20f;

        for (int slot = 1; slot <= 3; slot++)
        {
            bool exists = SaveSystem.Exists(slot);
            GUI.contentColor = exists ? new Color(0.85f, 0.9f, 0.8f) : new Color(0.65f, 0.62f, 0.55f);
            GUI.Label(new Rect(x, y, 110f, 26f), exists ? $"Слот {slot} •" : $"Слот {slot}", small);
            GUI.contentColor = Color.white;

            if (GUI.Button(new Rect(x + 96f, y, 68f, 26f), "Сохр.", _buttonStyle))
            {
                SaveSystem.SaveTo(slot);
                Notice($"Сохранено в слот {slot}");
            }
            GUI.enabled = exists;
            if (GUI.Button(new Rect(x + 170f, y, 70f, 26f), "Загр.", _buttonStyle))
            {
                if (SaveSystem.LoadFrom(slot))
                {
                    Notice($"Загружен слот {slot}");
                    SetPaused(false);
                }
                else Notice($"Слот {slot} пуст");
            }
            GUI.enabled = true;
            y += 30f;
        }

        return y + 8f;
    }

    /// <summary>Настройки в паузе: громкость, мышь, обзор, подсказки. Применяются сразу.</summary>
    private void DrawSettingsBlock(float x, float y, float w)
    {
        Settings.Load();

        float labelH = 16f;
        float sliderH = 16f;
        float row = labelH + sliderH + 6f;

        var small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
        small.normal.textColor = new Color(0.85f, 0.83f, 0.75f);

        GUI.Label(new Rect(x, y, w, labelH), $"Громкость: {Settings.MasterVolume * 100f:0}%", small);
        float v = GUI.HorizontalSlider(new Rect(x, y + labelH, w, sliderH), Settings.MasterVolume, 0f, 1f);
        if (!Mathf.Approximately(v, Settings.MasterVolume)) Settings.SetVolume(v);

        y += row;
        GUI.Label(new Rect(x, y, w, labelH), $"Чувствительность мыши: ×{Settings.MouseSensitivity:0.00}", small);
        float s = GUI.HorizontalSlider(new Rect(x, y + labelH, w, sliderH), Settings.MouseSensitivity, 0.3f, 2.5f);
        if (!Mathf.Approximately(s, Settings.MouseSensitivity)) Settings.SetSensitivity(s);

        y += row;
        GUI.Label(new Rect(x, y, w, labelH), $"Обзор камеры: {Settings.FieldOfView:0}°", small);
        float f = GUI.HorizontalSlider(new Rect(x, y + labelH, w, sliderH), Settings.FieldOfView, 50f, 85f);
        if (!Mathf.Approximately(f, Settings.FieldOfView)) Settings.SetFov(f);

        y += row;
        bool hints = GUI.Toggle(new Rect(x, y, w, labelH + 4f), Settings.ShowHints, "Показывать подсказку внизу");
        if (hints != Settings.ShowHints) Settings.SetShowHints(hints);

        y += labelH + 6f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"Счётчик FPS: {(Settings.ShowFps ? "вкл" : "выкл")}", _buttonStyle))
            Settings.SetShowFps(!Settings.ShowFps);

        y += 30f;
        if (GUI.Button(new Rect(x, y, w, 28f), "Сбросить настройки", _buttonStyle))
            Settings.ResetToDefaults();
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
