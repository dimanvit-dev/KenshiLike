using System.IO;
using UnityEngine;

/// <summary>
/// Стартовое меню: «Новая игра» (в этом же процессе, без перезапуска окна),
/// «Загрузить игру» (слоты 1..3), «Настройки» (игра/видео) и «Выход».
/// Пока меню открыто, время стоит — мир уже построен, но не живёт.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private enum Page { Main, Load, Settings }

    private GameBootstrap _bootstrap;
    private Page _page = Page.Main;
    private int _settingsTab;          // 0 — игра, 1 — видео
    private bool _skipTutorial;
    private bool _open = true;
    private GUIStyle _title, _sub, _dim, _button, _small, _heading;

    private void Awake()
    {
        _bootstrap = FindObjectOfType<GameBootstrap>();
        IsOpen = true;
        Time.timeScale = 0f;
    }

    private void Update()
    {
        if (!_open) return;
        if (_page != Page.Main && Input.GetKeyDown(KeyCode.Escape))
            _page = Page.Main;
    }

    private static bool AnySave()
    {
        for (int slot = 1; slot <= 3; slot++)
            if (SaveSystem.Exists(slot)) return true;
        return false;
    }

    private void OnGUI()
    {
        if (!_open) return;

        EnsureStyles();
        GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), "", _dim);
        GUI.Label(new Rect(0f, Screen.height * 0.14f, Screen.width, 72f), "KenshiLike", _title);
        GUI.Label(new Rect(0f, Screen.height * 0.14f + 72f, Screen.width, 30f),
            "пустошь, самурай, бандиты и волки", _sub);

        switch (_page)
        {
            case Page.Main: DrawMain(); break;
            case Page.Load: DrawLoad(); break;
            case Page.Settings: DrawSettings(); break;
        }

        GUI.Label(new Rect(0f, Screen.height - 46f, Screen.width, 24f),
            "F1 в игре — полное управление   |   ESC — пауза", _sub);
    }

    private void DrawMain()
    {
        float bw = 300f, bh = 46f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.38f;

        if (GUI.Button(new Rect(x, y, bw, bh), "Новая игра", _button))
        {
            if (_bootstrap != null)
                _bootstrap.StartNewGameFromMenu(_skipTutorial);
            Close();
            return;
        }

        y += bh + 4f;
        _skipTutorial = GUI.Toggle(new Rect(x + 4f, y, bw - 8f, 24f), _skipTutorial,
            "Пропустить обучение в новой игре");
        y += 30f;

        bool hasSave = AnySave();
        GUI.enabled = hasSave;
        if (GUI.Button(new Rect(x, y, bw, bh), "Загрузить игру", _button))
            _page = Page.Load;
        GUI.enabled = true;
        if (!hasSave)
            GUI.Label(new Rect(x, y + bh + 2f, bw, 20f), "Сохранений пока нет", _small);
        y += bh + (hasSave ? 10f : 30f);

        if (GUI.Button(new Rect(x, y, bw, bh), "Настройки", _button))
            _page = Page.Settings;
        y += bh + 10f;

        if (GUI.Button(new Rect(x, y, bw, bh), "Выход", _button))
            Application.Quit();
    }

    private void DrawLoad()
    {
        float bw = 360f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.38f;

        GUI.Label(new Rect(x, y, bw, 32f), "ЗАГРУЗКА СОХРАНЕНИЙ", _heading);
        y += 42f;

        for (int slot = 1; slot <= 3; slot++)
        {
            bool exists = SaveSystem.Exists(slot);
            GUI.contentColor = exists ? Color.white : new Color(0.65f, 0.62f, 0.55f);
            GUI.Label(new Rect(x, y + 4f, bw - 118f, 24f),
                exists ? $"Слот {slot} · {DescribeSave(slot)}" : $"Слот {slot} · пусто", _small);
            GUI.contentColor = Color.white;

            GUI.enabled = exists;
            if (GUI.Button(new Rect(x + bw - 110f, y, 110f, 28f), "Загрузить", _button))
            {
                if (_bootstrap != null && _bootstrap.LoadFromMenu(slot))
                {
                    Close();
                    return;
                }
            }
            GUI.enabled = true;
            y += 36f;
        }

        y += 10f;
        if (GUI.Button(new Rect(x, y, bw, 42f), "Назад", _button))
            _page = Page.Main;
    }

    private static string DescribeSave(int slot)
    {
        try
        {
            return File.GetLastWriteTime(SaveSystem.PathFor(slot)).ToString("dd.MM.yyyy HH:mm");
        }
        catch
        {
            return "есть сохранение";
        }
    }

    private void DrawSettings()
    {
        float bw = 340f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.31f;

        GUI.Label(new Rect(x, y, bw, 32f), "НАСТРОЙКИ", _heading);
        if (GUI.Button(new Rect(x - 122f, y + 2f, 110f, 30f), "← Назад", _button))
        {
            _page = Page.Main;
            return;
        }
        y += 38f;

        float half = bw * 0.5f;
        if (GUI.Button(new Rect(x, y, half - 4f, 28f), _settingsTab == 0 ? "● Игра" : "Игра", _button))
            _settingsTab = 0;
        if (GUI.Button(new Rect(x + half + 4f, y, half - 4f, 28f), _settingsTab == 1 ? "● Видео" : "Видео", _button))
            _settingsTab = 1;

        y += 38f;
        if (_settingsTab == 0) SettingsPanel.DrawGame(x, y, bw, _button);
        else SettingsPanel.DrawVideo(x, y, bw, _button);
    }

    private void Close()
    {
        _open = false;
        IsOpen = false;
        Time.timeScale = 1f;
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 64,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        _title.normal.textColor = new Color(1f, 0.87f, 0.55f);

        _sub = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20,
            alignment = TextAnchor.MiddleCenter
        };
        _sub.normal.textColor = new Color(0.92f, 0.90f, 0.84f);

        _heading = new GUIStyle(GUI.skin.label)
        {
            fontSize = 26,
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold
        };
        _heading.normal.textColor = new Color(1f, 0.87f, 0.55f);

        _small = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            alignment = TextAnchor.MiddleLeft
        };
        _small.normal.textColor = new Color(0.92f, 0.90f, 0.84f);

        _dim = new GUIStyle();
        _dim.normal.background = MakeTex(new Color(0.05f, 0.04f, 0.03f, 0.90f));

        _button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
    }

    private static Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }
}
