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

        // M40 (T-306): экран Destiny Board (F4) — ESC закрывает его, а не открывает паузу
        if (DestinyBoardUI.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) DestinyBoardUI.Close();
            return;
        }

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

        // T-317: тир зоны и опасность в HUD (цвет по тиру)
        var zoneStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        zoneStyle.normal.textColor = ZoneInfo.CurrentColor;
        GUI.Label(new Rect(Screen.width * 0.5f - 280f, 10f, 560f, 24f),
            $"Зона: {ZoneInfo.CurrentShortName} · {ZoneInfo.CurrentName}", zoneStyle);

        // T-357 (HB17): HUD опасности — красная рамка/плашка режима зоны, мигание при красной зоне
        DrawZoneRiskHud();

        // T-368 (HB20): HUD убежища — тир, рабочие, довольство, предупреждение о нехватке еды/золота
        DrawHideoutHud();

        // T-376 (HB21): HUD подземелья — название, этап/комнаты, таймер, модификаторы
        DrawDungeonHud();

        // T-381 (HB22): лента навыков — всплывающие сообщения о навыках/рангах/качестве/находках
        DrawSkillFeed();

        // T-387 (HB23): HUD-плашки — зона/тир/риск, вес/маунт, опыт ветки
        DrawHudPlates();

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


            // T-335: вес/грузоподъёмность и маунт
        {
            var wtStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleRight, fontSize = 13 };
            float cap = Weight.Limit;
            float cw = Weight.CurrentWeight;
            wtStyle.normal.textColor = Weight.OverEncumbered ? new Color(1f, 0.45f, 0.35f) : new Color(0.85f, 0.9f, 0.75f);
            string mount = MountCarry.Mounted ? $"конь T{MountCarry.Tier} · выносливость {MountCarry.Stamina:0}" : "F8 — конь";
            GUI.Label(new Rect(Screen.width - 390f, Screen.height - 82f, 374f, 22f),
                $"Вес: {cw:0.0}/{cap:0} кг{(Weight.OverEncumbered ? " · ПЕРЕГРУЗ" : "")} · {mount}", wtStyle);
            if (MountCarry.Mounted)
            {
                GUI.color = new Color(0.08f, 0.08f, 0.09f, 0.75f);
                GUI.DrawTexture(new Rect(Screen.width - 430f, Screen.height - 54f, 180f, 10f), Texture2D.whiteTexture);
                GUI.color = new Color(0.95f, 0.72f, 0.3f);
                GUI.DrawTexture(new Rect(Screen.width - 428f, Screen.height - 52f, 176f * Mathf.Clamp01(MountCarry.Stamina / MountCarry.MaxStamina), 6f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }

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
        if (Tutorial.Active && GUI.Button(new Rect(x + bw + 10f, y + bh + 6f, 200f, bh), "Пропустить обучение", _buttonStyle))
            Tutorial.Skip();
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
        SettingsPanel.DrawVideo(x, y, w, _buttonStyle);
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
        SettingsPanel.DrawGame(x, y, w, _buttonStyle);
    }

    /// <summary>T-368 (HB20): HUD убежища — тир, рабочие, довольство, предупреждение о нехватке еды/золота.</summary>
    private void DrawHideoutHud()
    {
        if (!Settings.ShowHints) return;

        int tier = HideoutTiers.CurrentTier;
        int workers = HideoutWorkers.TotalWorkers();
        int workerLimit = HideoutTiers.Bonuses(tier).workerLimit;
        int satisfaction = HideoutUpkeep.Satisfaction;
        int food = Inventory.Get("еда");
        int gold = Inventory.Get("золото");

        // Предупреждение о нехватке еды/золота
        string warning = "";
        if (food <= 0 && workers > 0) warning = " · НЕТ ЕДЫ ДЛЯ РАБОЧИХ!";
        else if (gold <= 0 && workers > 0) warning = " · НЕТ ЗОЛОТА НА зарплату!";

        var style = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperRight, fontSize = 14 };
        style.normal.textColor = warning.Length > 0 ? new Color(1f, 0.4f, 0.3f) : new Color(0.7f, 0.85f, 0.7f);
        GUI.Label(new Rect(Screen.width - 500f, 12f, 484f, 24f),
            $"Убежище: T{tier} · Рабочие: {workers}/{workerLimit} · Довольство: {satisfaction}{warning}", style);
    }

    /// <summary>T-376 (HB21): HUD подземелья — название, этап/комнаты, таймер, модификаторы, предупреждение о времени.</summary>
    private void DrawDungeonHud()
    {
        if (!Settings.ShowHints) return;
        if (!DungeonEntrance.InDungeon) return;

        // Название и этап
        int tier = DungeonRun.CurrentTier;
        int rooms = DungeonRun.RoomsCleared;
        int totalRooms = DungeonRun.TotalRooms;
        float timeLeft = DungeonTimer.TimeRemaining;

        var style = new GUIStyle(_labelStyle) { alignment = TextAnchor.LowerCenter, fontSize = 15, fontStyle = FontStyle.Bold };
        style.normal.textColor = timeLeft < 30f ? new Color(1f, 0.3f, 0.25f) : new Color(0.9f, 0.8f, 0.5f);

        string mods = "";
        var modifiers = DungeonModifiers.ActiveModifiers();
        if (modifiers.Count > 0)
            mods = " · Модификаторы: " + string.Join(", ", modifiers.ConvertAll(m => m.name));

        string timeWarning = timeLeft < 30f ? " · ВРЕМЯ НА ИСЧЕРПАНИИ!" : "";
        GUI.Label(new Rect(0f, Screen.height - 60f, Screen.width, 24f),
            $"Подземелье T{tier} · Комнаты: {rooms}/{totalRooms} · Время: {timeLeft:0} с{timeWarning}{mods}", style);
    }

    /// <summary>T-381 (HB22): лента навыков — всплывающие сообщения (нижняя левая часть, стек снизу вверх, затухание по возрасту).</summary>
    private void DrawSkillFeed()
    {
        if (!Settings.ShowHints) return;

        var messages = SkillFeed.ActiveMessages();
        if (messages.Count == 0) return;

        var style = new GUIStyle(_labelStyle) { alignment = TextAnchor.LowerLeft, fontSize = 15, fontStyle = FontStyle.Bold };
        float y = Screen.height - 90f;
        // Стек снизу вверх: новые сообщения выше
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            var msg = messages[i];
            // Затухание: альфа падает с возрастом
            float fade = Mathf.Clamp01(1f - msg.age / msg.lifetime);
            var color = msg.color;
            color.a *= fade;
            style.normal.textColor = color;
            GUI.Label(new Rect(16f, y - i * 24f, 500f, 22f), msg.text, style);
        }
    }

    /// <summary>T-357 (HB17): HUD опасности — красная рамка/плашка режима зоны, мигание при красной зоне, подсказка о потере лута.</summary>
    private void DrawZoneRiskHud()
    {
        // Отключаемо в настройках (используем ShowHints как общий переключатель подсказок; отдельной настройки нет — упрощённо)
        if (!Settings.ShowHints) return;

        var mode = ZoneRiskWarningState.Current;
        if (mode == ZoneRisk.RiskMode.Safe) return; // безопасная зона — без рамки

        // Мигание при красной зоне: альфа пульсирует
        float alpha = mode == ZoneRisk.RiskMode.Red
            ? 0.35f + 0.25f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) // мигание 0.1..0.6
            : 0.25f; // серая зона — статичная рамка

        // Рамка по экрану (красная/оранжевая кайма)
        Color frameColor = mode == ZoneRisk.RiskMode.Red
            ? new Color(0.9f, 0.15f, 0.1f, alpha)
            : new Color(0.9f, 0.6f, 0.2f, alpha);
        GUI.color = frameColor;
        const float border = 6f;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, border), Texture2D.whiteTexture); // верх
        GUI.DrawTexture(new Rect(0f, Screen.height - border, Screen.width, border), Texture2D.whiteTexture); // низ
        GUI.DrawTexture(new Rect(0f, 0f, border, Screen.height), Texture2D.whiteTexture); // лево
        GUI.DrawTexture(new Rect(Screen.width - border, 0f, border, Screen.height), Texture2D.whiteTexture); // право
        GUI.color = Color.white;

        // Плашка режима зоны + подсказка о потере лута
        var plateStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperCenter, fontSize = 16, fontStyle = FontStyle.Bold };
        plateStyle.normal.textColor = mode == ZoneRisk.RiskMode.Red
            ? new Color(1f, 0.3f, 0.25f)
            : new Color(1f, 0.7f, 0.3f);
        string plateText = mode == ZoneRisk.RiskMode.Red
            ? "КРАСНАЯ ЗОНА — при нокауте теряется до половины золота! Страхуйте снаряжение"
            : "Серая зона — при нокауте потеря части золота (страховка снижает потери)";
        GUI.Label(new Rect(0f, 40f, Screen.width, 22f), plateText, plateStyle);
    }

    /// <summary>T-387 (HB23): HUD-плашки — компактные индикаторы зоны/тира/риска, веса/маунта и опыта ветки в правом верхнем углу.</summary>
    private void DrawHudPlates()
    {
        if (!Settings.ShowHints) return;

        const float plateW = 180f, plateH = 20f, gap = 4f;
        float x = Screen.width - plateW - 16f;
        float y = 16f;

        var style = new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 13, fontStyle = FontStyle.Bold };
        var boxStyle = new GUIStyle();
        boxStyle.normal.background = MakeTex(1, 1, new Color(0.05f, 0.05f, 0.07f, 0.65f));

        // Плашка 1: зона и тир
        GUI.Box(new Rect(x, y, plateW, plateH), "", boxStyle);
        style.normal.textColor = ZoneInfo.CurrentColor;
        string zoneText = $"Зона: {ZoneInfo.CurrentShortName} (T{ZoneDanger.TierAt(PlayerPosition())})";
        GUI.Label(new Rect(x + 6f, y + 2f, plateW - 12f, plateH - 4f), zoneText, style);
        y += plateH + gap;

        // Плашка 2: риск-режим
        var mode = ZoneRiskWarningState.Current;
        if (mode != ZoneRisk.RiskMode.Safe)
        {
            GUI.Box(new Rect(x, y, plateW, plateH), "", boxStyle);
            style.normal.textColor = mode == ZoneRisk.RiskMode.Red
                ? new Color(1f, 0.3f, 0.25f)
                : new Color(1f, 0.7f, 0.3f);
            string riskText = mode == ZoneRisk.RiskMode.Red ? "Риск: КРАСНЫЙ" : "Риск: Серый";
            GUI.Label(new Rect(x + 6f, y + 2f, plateW - 12f, plateH - 4f), riskText, style);
            y += plateH + gap;
        }

        // Плашка 3: вес и маунт
        GUI.Box(new Rect(x, y, plateW, plateH), "", boxStyle);
        style.normal.textColor = Weight.OverEncumbered ? new Color(1f, 0.4f, 0.3f) : new Color(0.7f, 0.85f, 0.9f);
        string weightText = $"Вес: {Weight.CurrentWeight:0.0}/{Weight.Limit:0} кг";
        if (MountCarry.HasMount)
            weightText += MountCarry.Mounted ? $" · Маунт T{MountCarry.Tier} (+{MountCarry.CarryBonusKg:0} кг)" : " · Маунт (снять?)";
        GUI.Label(new Rect(x + 6f, y + 2f, plateW - 12f, plateH - 4f), weightText, style);
        y += plateH + gap;

        // Плашка 4: опыт самой слабой ветки крафта (всплывающий при действии — через SkillFeed, здесь статично)
        string branch = MasteryTicker.WeakestCraftBranch();
        if (!string.IsNullOrEmpty(branch))
        {
            GUI.Box(new Rect(x, y, plateW, plateH), "", boxStyle);
            style.normal.textColor = new Color(0.6f, 0.9f, 0.6f);
            string branchText = $"Ветка: {branch}";
            GUI.Label(new Rect(x + 6f, y + 2f, plateW - 12f, plateH - 4f), branchText, style);
        }
    }

    private static Vector3 PlayerPosition()
    {
        var p = GameObject.Find("Player");
        return p != null ? p.transform.position : Vector3.zero;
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
