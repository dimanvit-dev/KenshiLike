using UnityEngine;

/// <summary>
/// Общие блоки настроек для меню паузы и стартового меню:
/// «Игра» (звук, мышь, обзор, подсказки, FPS) и «Видео» (разрешение, экран,
/// качество, сглаживание, VSync, тени, дальность). Применяются сразу.
/// </summary>
public static class SettingsPanel
{
    public static void DrawGame(float x, float y, float w, GUIStyle buttonStyle)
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
        if (GUI.Button(new Rect(x, y, w, 24f), $"Постобработка: {(Settings.PostFx ? "вкл" : "выкл")}", buttonStyle))
            Settings.SetPostFx(!Settings.PostFx);

        y += 30f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"Счётчик FPS: {(Settings.ShowFps ? "вкл" : "выкл")}", buttonStyle))
            Settings.SetShowFps(!Settings.ShowFps);

        y += 30f;
        if (GUI.Button(new Rect(x, y, w, 28f), "Сбросить настройки", buttonStyle))
            Settings.ResetToDefaults();
    }

    public static void DrawVideo(float x, float y, float w, GUIStyle buttonStyle)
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

        if (GUI.Button(new Rect(x, y, 30f, 24f), "◀", buttonStyle))
        {
            int next = (idx - 1 + Settings.Resolutions.Count) % Settings.Resolutions.Count;
            var r = Settings.Resolutions[next];
            Settings.SetResolution(r.x, r.y);
        }
        if (GUI.Button(new Rect(x + w - 30f, y, 30f, 24f), "▶", buttonStyle))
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
        if (GUI.Button(new Rect(x, y, w, 24f), $"Экран: {modeName}", buttonStyle))
            Settings.SetScreenMode((Settings.ScreenMode + 1) % 3);

        y += 28f;
        string qualityName = Settings.QualityLevel == 0 ? "низкое"
                           : Settings.QualityLevel == 1 ? "среднее" : "высокое";
        if (GUI.Button(new Rect(x, y, w, 24f), $"Качество: {qualityName}", buttonStyle))
            Settings.SetQualityLevel((Settings.QualityLevel + 1) % 3);

        y += 28f;
        string aaName = Settings.AntiAliasing <= 0 ? "выкл"
                      : (Settings.AntiAliasing <= 2 ? "2×" : "4×");
        if (GUI.Button(new Rect(x, y, w, 24f), $"Сглаживание: {aaName}", buttonStyle))
            Settings.SetAntiAliasing(Settings.AntiAliasing <= 0 ? 2 : (Settings.AntiAliasing <= 2 ? 4 : 0));

        y += 28f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"VSync: {(Settings.VSync ? "вкл" : "выкл")}", buttonStyle))
            Settings.SetVSync(!Settings.VSync);

        y += 28f;
        string shadowName = Settings.ShadowMode == 0 ? "выкл" : (Settings.ShadowMode == 1 ? "мягкие" : "жёсткие");
        if (GUI.Button(new Rect(x, y, w, 24f), $"Тени: {shadowName}", buttonStyle))
            Settings.SetShadowMode((Settings.ShadowMode + 1) % 3);

        y += 28f;
        if (GUI.Button(new Rect(x, y, w, 24f), $"Дальность: {Settings.ViewDistance:0} м", buttonStyle))
            Settings.SetViewDistance(Settings.ViewDistance >= 800f ? 300f
                                    : (Settings.ViewDistance >= 500f ? 900f : 600f));

        y += 30f;
        if (GUI.Button(new Rect(x, y, w, 28f), "Сбросить видео", buttonStyle))
            Settings.ResetVideo();
    }
}
