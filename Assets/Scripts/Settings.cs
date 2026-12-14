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

    private static bool _loaded;

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyVolume, DefaultVolume));
        MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(KeySens, DefaultSensitivity), 0.3f, 2.5f);
        FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(KeyFov, DefaultFov), 50f, 85f);
        ShowHints = PlayerPrefs.GetInt(KeyHints, 1) == 1;
    }

    /// <summary>Применить к звуку и камере (вызывается после загрузки и при изменении).</summary>
    public static void Apply()
    {
        Load();
        AudioListener.volume = MasterVolume;

        var cam = Camera.main;
        if (cam != null) cam.fieldOfView = FieldOfView;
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

    public static void ResetToDefaults()
    {
        _loaded = true;
        MasterVolume = DefaultVolume;
        MouseSensitivity = DefaultSensitivity;
        FieldOfView = DefaultFov;
        ShowHints = true;

        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        PlayerPrefs.SetFloat(KeySens, MouseSensitivity);
        PlayerPrefs.SetFloat(KeyFov, FieldOfView);
        PlayerPrefs.SetInt(KeyHints, 1);
        Apply();
    }
}
