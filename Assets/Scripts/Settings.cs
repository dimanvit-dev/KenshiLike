using UnityEngine;

/// <summary>
/// Настройки игрока (Agent A): громкость, чувствительность мыши, обзор и подсказки.
/// Хранятся в PlayerPrefs, применяются сразу — меню паузы (ESC) правит их ползунками.
/// </summary>
public static class Settings
{
    private const string KeyVolume = "kl_volume";
    private const string KeySens = "kl_mouse_sensitivity";
    private const string KeyFov = "kl_fov";
    private const string KeyHints = "kl_show_hints";
    private const string KeyShadow = "kl_shadow";
    private const string KeyView = "kl_view_distance";
    private const string KeyFps = "kl_show_fps";

    public const float DefaultVolume = 0.55f;
    public const float DefaultSensitivity = 1f;
    public const float DefaultFov = 60f;

    /// <summary>Общая громкость 0..1 (AudioListener).</summary>
    public static float MasterVolume { get; private set; } = DefaultVolume;

    /// <summary>Множитель чувствительности мыши 0.3..2.5.</summary>
    public static float MouseSensitivity { get; private set; } = DefaultSensitivity;

    /// <summary>Угол обзора камеры 50..85.</summary>
    public static float FieldOfView { get; private set; } = DefaultFov;

    /// <summary>Показывать нижнюю строку-подсказку в HUD.</summary>
    public static bool ShowHints { get; private set; } = true;

    /// <summary>Тени: 0 — выкл, 1 — мягкие, 2 — жёсткие (для слабых машин).</summary>
    public static int ShadowMode { get; private set; } = 1;

    /// <summary>Дальность прорисовки камеры: 300 / 600 / 900 м.</summary>
    public static float ViewDistance { get; private set; } = 600f;

    /// <summary>Показывать счётчик кадров (F3).</summary>
    public static bool ShowFps { get; private set; }

    private static bool _loaded;

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolume, DefaultVolume));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySens, DefaultSensitivity), 0.3f, 2.5f);
        FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(KeyFov, DefaultFov), 50f, 85f);
        ShowHints = PlayerPrefs.GetInt(KeyHints, 1) == 1;
        ShadowMode = Mathf.Clamp(PlayerPrefs.GetInt(KeyShadow, 1), 0, 2);
        ViewDistance = Mathf.Clamp(PlayerPrefs.GetFloat(KeyView, 600f), 300f, 900f);
        ShowFps = PlayerPrefs.GetInt(KeyFps, 0) == 1;
    }

    /// <summary>Применить к звуку, камере, солнцу и счётчику кадров.</summary>
    public static void Apply()
    {
        Load();
        AudioListener.volume = MasterVolume;

        var cam = Camera.main;
        if (cam != null)
        {
            cam.fieldOfView = FieldOfView;
            cam.farClipPlane = ViewDistance;
        }

        var sun = DayNightCycle.SunOverride;
        if (sun != null)
            sun.shadows = ShadowMode == 0 ? LightShadows.None
                         : ShadowMode == 1 ? LightShadows.Soft
                         : LightShadows.Hard;
    }

    public static void SetVolume(float value)
    {
        Load();
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        AudioListener.volume = MasterVolume;
    }

    public static void SetSensitivity(float value)
    {
        Load();
        MouseSensitivity = Mathf.Clamp(value, 0.3f, 2.5f);
        PlayerPrefs.SetFloat(KeySens, MouseSensitivity);
    }

    public static void SetFov(float value)
    {
        Load();
        FieldOfView = Mathf.Clamp(value, 50f, 85f);
        PlayerPrefs.SetFloat(KeyFov, FieldOfView);
        var cam = Camera.main;
        if (cam != null) cam.fieldOfView = FieldOfView;
    }

    public static void SetShowHints(bool value)
    {
        Load();
        ShowHints = value;
        PlayerPrefs.SetInt(KeyHints, value ? 1 : 0);
    }

    public static void SetShadowMode(int mode)
    {
        Load();
        ShadowMode = Mathf.Clamp(mode, 0, 2);
        PlayerPrefs.SetInt(KeyShadow, ShadowMode);
        Apply();
    }

    public static void SetViewDistance(float distance)
    {
        Load();
        ViewDistance = Mathf.Clamp(distance, 300f, 900f);
        PlayerPrefs.SetFloat(KeyView, ViewDistance);
        var cam = Camera.main;
        if (cam != null) cam.farClipPlane = ViewDistance;
    }

    public static void SetShowFps(bool value)
    {
        Load();
        ShowFps = value;
        PlayerPrefs.SetInt(KeyFps, value ? 1 : 0);
    }

    public static void ResetToDefaults()
    {
        _loaded = true;
        MasterVolume = DefaultVolume;
        MouseSensitivity = DefaultSensitivity;
        FieldOfView = DefaultFov;
        ShowHints = true;
        ShadowMode = 1;
        ViewDistance = 600f;
        ShowFps = false;

        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        PlayerPrefs.SetFloat(KeySens, MouseSensitivity);
        PlayerPrefs.SetFloat(KeyFov, FieldOfView);
        PlayerPrefs.SetInt(KeyHints, 1);
        PlayerPrefs.SetInt(KeyShadow, ShadowMode);
        PlayerPrefs.SetFloat(KeyView, ViewDistance);
        PlayerPrefs.SetInt(KeyFps, 0);
        Apply();
    }
}
