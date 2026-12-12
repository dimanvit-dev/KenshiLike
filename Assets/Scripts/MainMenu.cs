using UnityEngine;

/// <summary>
/// Стартовое меню: «Новая игра» (удаляет сохранение и перезапускает процесс, чтобы
/// сбросились статические системы), «Продолжить» (если есть save.json), «Выход».
/// Пока меню открыто, время стоит — мир уже построен, но не живёт.
/// </summary>
public class MainMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private bool _open = true;
    private bool _hasSave;
    private GUIStyle _title, _sub, _dim, _button;

    private void Awake()
    {
        _hasSave = System.IO.File.Exists(SaveSystem.FilePath);
        IsOpen = true;
        Time.timeScale = 0f;
    }

    private void OnGUI()
    {
        if (!_open) return;

        EnsureStyles();
        GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), "", _dim);
        GUI.Label(new Rect(0f, Screen.height * 0.20f, Screen.width, 72f), "KenshiLike", _title);
        GUI.Label(new Rect(0f, Screen.height * 0.20f + 72f, Screen.width, 30f),
            "пустошь, самурай, бандиты и волки", _sub);

        float bw = 300f, bh = 48f;
        float x = Screen.width * 0.5f - bw * 0.5f;
        float y = Screen.height * 0.44f;

        if (GUI.Button(new Rect(x, y, bw, bh), "Новая игра", _button))
        {
            // Стираем сохранение и перезапускаемся с флагом -newgame: свежий процесс
            // гарантированно не загрузит старый прогресс, даже если файл не удалился
            SaveSystem.Delete();
            AppRestart.Restart("-newgame");
        }

        if (_hasSave && GUI.Button(new Rect(x, y + bh + 12f, bw, bh), "Продолжить", _button))
            Close();

        if (GUI.Button(new Rect(x, y + 2f * (bh + 12f), bw, bh), "Выход", _button))
            Application.Quit();

        GUI.Label(new Rect(0f, Screen.height - 46f, Screen.width, 24f),
            "F1 в игре — полное управление   |   ESC — пауза", _sub);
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
