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
    private string _deathReason = "";
    private Transform _player;

    private const string Text =
        "WASD — движение   |   Shift — бег   |   Space — прыжок\n" +
        "Зажать ПКМ / Q,E — вращение камеры   |   Колесо — зум   |   ЛКМ — удар мечом\n" +
        "Tab — инвентарь   |   F5 — сохранить   |   F9 — загрузить   |   ESC — выход";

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
        if (Input.GetKeyDown(KeyCode.Escape))
            Application.Quit();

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

        if (!_gameOver)
        {
            // Подсказка управления
            GUI.Label(new Rect(16f, Screen.height - 60f, Screen.width - 32f, 44f), Text, _labelStyle);

            // Здоровье и счётчик убийств
            var player = GameObject.Find("Player");
            if (player != null)
            {
                var combat = player.GetComponent<SwordCombat>();
                int hp = combat != null ? Mathf.CeilToInt(Mathf.Max(0f, combat.Health)) : 0;
                Color hpColor = hp > 60 ? new Color(0.5f, 0.9f, 0.4f) : (hp > 25 ? new Color(0.95f, 0.8f, 0.3f) : new Color(0.95f, 0.3f, 0.25f));
                var hpStyle = new GUIStyle(_labelStyle) { alignment = TextAnchor.UpperLeft };
                hpStyle.normal.textColor = hpColor;
                GUI.Label(new Rect(16f, 12f, 560f, 28f),
                    $"Здоровье: {hp}   |   Волков убито: {Wolf.KillCount}   |   Уровень: {GameProgress.PlayerLevel}   |   Бандитов убито: {GameProgress.BanditsKilled}", hpStyle);
            }

            // Всплывающее сообщение (гейт уровня бандитов и т.п.)
            if (!string.IsNullOrEmpty(_notice) && Time.realtimeSinceStartup < _noticeUntil)
                GUI.Label(new Rect(0f, 64f, Screen.width, 32f), _notice, _noticeStyle);

            // Панель инвентаря (Tab)
            if (_invOpen)
            {
                float pw = 320f;
                var lines = new System.Collections.Generic.List<string>();
                foreach (var kv in Inventory.Entries)
                    lines.Add($"{kv.Key}: {kv.Value}");

                float ph = Mathf.Min(90f + lines.Count * 26f, Screen.height - 140f);
                var px = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
                GUI.Box(px, "", _dimStyle);

                var titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    alignment = TextAnchor.UpperCenter,
                    fontStyle = FontStyle.Bold
                };
                titleStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(px.x, px.y + 8f, pw, 30f), "Инвентарь (Tab — закрыть)", titleStyle);

                var listStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    alignment = TextAnchor.UpperLeft
                };
                listStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
                float ly = px.y + 44f;
                foreach (var line in lines)
                {
                    GUI.Label(new Rect(px.x + 18f, ly, pw - 36f, 24f), line, listStyle);
                    ly += 26f;
                    if (ly > px.yMax - 30f) break;
                }
                if (lines.Count == 0)
                    GUI.Label(new Rect(px.x + 18f, ly, pw - 36f, 24f), "Пусто: убейте волка или бандита", listStyle);
            }

            // Кнопка выхода
            if (GUI.Button(new Rect(Screen.width - 132f, 12f, 116f, 32f), "Выход (ESC)", _buttonStyle))
                Application.Quit();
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