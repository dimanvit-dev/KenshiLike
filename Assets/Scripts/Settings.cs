using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Настройки игрока (Agent A): звук, мышь, обзор, подсказки и видео (разрешение,
/// режим экрана, качество, сглаживание, VSync, тени, дальность). Хранятся в PlayerPrefs,
/// применяются сразу — меню паузы (ESC) правит их ползунками и кнопками.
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
    private const string KeyPostFx = "kl_postfx";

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

    /// <summary>Постобработка камеры (bloom, ACES, цветокоррекция, виньетка, FXAA).</summary>
    public static bool PostFx { get; private set; } = true;

    // ---- видео (M23) ----
    private const string KeyResW = "kl_res_w";
    private const string KeyResH = "kl_res_h";
    private const string KeyScreenMode = "kl_screen_mode";
    private const string KeyQuality = "kl_quality";
    private const string KeyAA = "kl_aa";
    private const string KeyVSync = "kl_vsync";

    /// <summary>Ширина выбранного разрешения (0 — текущее/по флагу запуска).</summary>
    public static int ResolutionWidth { get; private set; }

    /// <summary>Высота выбранного разрешения (0 — текущее/по флагу запуска).</summary>
    public static int ResolutionHeight { get; private set; }

    /// <summary>Режим экрана: 0 — окно, 1 — полноэкранное окно, 2 — полный экран.</summary>
    public static int ScreenMode { get; private set; }

    /// <summary>Качество графики 0..2 (низкое/среднее/высокое).</summary>
    public static int QualityLevel { get; private set; } = 1;

    /// <summary>Сглаживание: 0, 2 или 4 (множитель MSAA).</summary>
    public static int AntiAliasing { get; private set; }

    /// <summary>Вертикальная синхронизация.</summary>
    public static bool VSync { get; private set; } = true;

    /// <summary>Список доступных разрешений (без дублей, по возрастанию площади).</summary>
    public static List<Vector2Int> Resolutions { get; private set; } = new List<Vector2Int>();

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
        PostFx = PlayerPrefs.GetInt(KeyPostFx, 1) == 1;

        ResolutionWidth = PlayerPrefs.GetInt(KeyResW, 0);
        ResolutionHeight = PlayerPrefs.GetInt(KeyResH, 0);
        ScreenMode = Mathf.Clamp(PlayerPrefs.GetInt(KeyScreenMode, 0), 0, 2);
        QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, 1), 0, 2);
        AntiAliasing = PlayerPrefs.GetInt(KeyAA, 0);
        VSync = PlayerPrefs.GetInt(KeyVSync, 1) == 1;

        BuildResolutionList();
    }

    private static void BuildResolutionList()
    {
        if (Resolutions.Count > 0) return;
        var seen = new HashSet<string>();

        foreach (var r in Screen.resolutions)
        {
            if (r.width < 800 || r.height < 600) continue;
            string key = r.width + "x" + r.height;
            if (!seen.Add(key)) continue;
            Resolutions.Add(new Vector2Int(r.width, r.height));
        }

        Resolutions.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
        if (Resolutions.Count == 0)
            Resolutions.Add(new Vector2Int(Mathf.Max(1024, Screen.width), Mathf.Max(600, Screen.height)));
    }

    /// <summary>Текущее разрешение: выбранное или фактическое.</summary>
    public static Vector2Int CurrentResolution =>
        ResolutionWidth > 0 && ResolutionHeight > 0
            ? new Vector2Int(ResolutionWidth, ResolutionHeight)
            : new Vector2Int(Screen.width, Screen.height);

    /// <summary>
    /// Применить к звуку, камере, солнцу, качеству и экрану. Разрешение не трогаем,
    /// если игра запущена с -screen-width/-screen-height (так работают тесты и скриншоты).
    /// </summary>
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
        {
            sun.shadows = ShadowMode == 0 ? LightShadows.None
                         : ShadowMode == 1 ? LightShadows.Soft
                         : LightShadows.Hard;
            sun.shadowStrength = ShadowMode == 0 ? 0f : 0.82f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.35f;
        }

        QualitySettings.SetQualityLevel(QualityLevel, true);
        QualitySettings.shadows = ShadowMode == 0 ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowDistance = ShadowMode == 0 ? 30f : (QualityLevel >= 2 ? 130f : 95f);
        QualitySettings.shadowCascades = 4;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.antiAliasing = AntiAliasing;
        QualitySettings.vSyncCount = VSync ? 1 : 0;

        if (!HasResolutionArg() && ResolutionWidth > 0 && ResolutionHeight > 0)
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, ToFullScreenMode(ScreenMode));
    }

    private static bool HasResolutionArg()
    {
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-screen-width" || arg == "-screen-height") return true;
        return false;
    }

    private static FullScreenMode ToFullScreenMode(int mode) =>
        mode == 1 ? FullScreenMode.FullScreenWindow
        : mode == 2 ? FullScreenMode.ExclusiveFullScreen
        : FullScreenMode.Windowed;

    public static void SetResolution(int width, int height)
    {
        Load();
        ResolutionWidth = Mathf.Max(0, width);
        ResolutionHeight = Mathf.Max(0, height);
        PlayerPrefs.SetInt(KeyResW, ResolutionWidth);
        PlayerPrefs.SetInt(KeyResH, ResolutionHeight);
        if (!HasResolutionArg() && ResolutionWidth > 0 && ResolutionHeight > 0)
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, ToFullScreenMode(ScreenMode));
    }

    public static void SetScreenMode(int mode)
    {
        Load();
        ScreenMode = Mathf.Clamp(mode, 0, 2);
        PlayerPrefs.SetInt(KeyScreenMode, ScreenMode);
        var res = CurrentResolution;
        Screen.SetResolution(res.x, res.y, ToFullScreenMode(ScreenMode));
    }

    public static void SetQualityLevel(int level)
    {
        Load();
        QualityLevel = Mathf.Clamp(level, 0, 2);
        PlayerPrefs.SetInt(KeyQuality, QualityLevel);
        QualitySettings.SetQualityLevel(QualityLevel, true);
    }

    public static void SetAntiAliasing(int aa)
    {
        Load();
        AntiAliasing = aa <= 0 ? 0 : (aa <= 2 ? 2 : 4);
        PlayerPrefs.SetInt(KeyAA, AntiAliasing);
        QualitySettings.antiAliasing = AntiAliasing;
    }

    public static void SetVSync(bool on)
    {
        Load();
        VSync = on;
        PlayerPrefs.SetInt(KeyVSync, on ? 1 : 0);
        QualitySettings.vSyncCount = on ? 1 : 0;
    }

    /// <summary>Сброс только видеонастроек: 1280×720, окно, среднее качество, без сглаживания.</summary>
    public static void ResetVideo()
    {
        ResolutionWidth = 1280;
        ResolutionHeight = 720;
        ScreenMode = 0;
        QualityLevel = 1;
        AntiAliasing = 0;
        VSync = true;

        PlayerPrefs.SetInt(KeyResW, ResolutionWidth);
        PlayerPrefs.SetInt(KeyResH, ResolutionHeight);
        PlayerPrefs.SetInt(KeyScreenMode, ScreenMode);
        PlayerPrefs.SetInt(KeyQuality, QualityLevel);
        PlayerPrefs.SetInt(KeyAA, AntiAliasing);
        PlayerPrefs.SetInt(KeyVSync, 1);

        Apply();
        if (!HasResolutionArg())
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, FullScreenMode.Windowed);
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

    public static void SetPostFx(bool value)
    {
        Load();
        PostFx = value;
        PlayerPrefs.SetInt(KeyPostFx, value ? 1 : 0);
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
        PostFx = true;
        ResolutionWidth = 0;
        ResolutionHeight = 0;
        ScreenMode = 0;
        QualityLevel = 1;
        AntiAliasing = 0;
        VSync = true;

        PlayerPrefs.SetFloat(KeyVolume, MasterVolume);
        PlayerPrefs.SetFloat(KeySens, MouseSensitivity);
        PlayerPrefs.SetFloat(KeyFov, FieldOfView);
        PlayerPrefs.SetInt(KeyHints, 1);
        PlayerPrefs.SetInt(KeyShadow, ShadowMode);
        PlayerPrefs.SetFloat(KeyView, ViewDistance);
        PlayerPrefs.SetInt(KeyFps, 0);
        PlayerPrefs.SetInt(KeyPostFx, 1);
        PlayerPrefs.SetInt(KeyResW, 0);
        PlayerPrefs.SetInt(KeyResH, 0);
        PlayerPrefs.SetInt(KeyScreenMode, 0);
        PlayerPrefs.SetInt(KeyQuality, 1);
        PlayerPrefs.SetInt(KeyAA, 0);
        PlayerPrefs.SetInt(KeyVSync, 1);
        Apply();
    }
}
