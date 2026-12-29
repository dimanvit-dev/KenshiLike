using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Цикл дня/ночи и пыльные бури в стиле Kenshi.
/// Время суток: 0-24 часа, скорость настраивается. Пыльная буря: случайное событие,
/// затемнение неба, усиление тумана, частицы пыли, снижение видимости.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    [Header("Время")]
    [SerializeField] private float dayLengthSeconds = 600f; // реальных секунд в одних игровых сутках
    [SerializeField] private float timeScale = 1f;
    private float _timeOfDay = 8f; // начинаем с утра (8 часов)

    [Header("Солнце")]
    [SerializeField] private float sunIntensityDay = 1.15f;
    [SerializeField] private float sunIntensityNight = 0.24f;
    [SerializeField] private Color sunColorDay = new Color(1f, 0.93f, 0.80f);
    [SerializeField] private Color sunColorNight = new Color(0.4f, 0.45f, 0.6f);
    private Light _sun;

    [Header("Небо и туман")]
    [SerializeField] private Color fogColorDay = new Color(0.70f, 0.62f, 0.48f);
    [SerializeField] private Color fogColorNight = new Color(0.15f, 0.18f, 0.25f);
    [SerializeField] private float fogStartDay = 40f;
    [SerializeField] private float fogEndDay = 210f;
    [SerializeField] private float fogStartNight = 20f;
    [SerializeField] private float fogEndNight = 120f;

    [Header("Пыльная буря")]
    [SerializeField] private float stormChancePerMinute = 0.05f; // шанс бури в минуту
    [SerializeField] private float stormDuration = 45f; // длительность бури (сек)
    [SerializeField] private float stormCooldown = 180f; // кулдаун между бурями
    private bool _stormActive;
    private float _stormTimer;
    private float _stormCooldownTimer;
    private ParticleSystem _dustParticles;
    private GameObject _dustGo;
    private Transform _player;

    public float TimeOfDay => _timeOfDay;
    public bool IsStorm => _stormActive;

    /// <summary>B-50: буря сейчас (публичное свойство для обнаружения).</summary>
    public static bool IsStormNow => Instance != null && Instance._stormActive;

    /// <summary>B-50: множитель обнаружения в бурю (1 вне бури, 0.6 в бурю).</summary>
    public static float StormMul => IsStormNow ? 0.6f : 1f;

    private static DayNightCycle Instance;

    /// <summary>B-28: перенести время на 7:00 следующего дня (ночлег в постоялом дворе).</summary>
    public static void SkipToMorning()
    {
        var instance = FindObjectOfType<DayNightCycle>();
        if (instance == null) return;
        // Текущее время → 7:00 следующего дня: если сейчас ночь (>20 или <6), то +1 день до 7:00, иначе +1 день до 7:00
        float current = instance._timeOfDay;
        float target = 7f;
        // Если сейчас после полудня — считаем, что «завтра» = +1 день; если до полудня — тоже +1 (ночлег всегда до утра)
        instance._timeOfDay = target;
        Debug.Log($"[Inn] время перенесено на {target:0.0}:00 (было {current:0.0})");
    }

    /// <summary>B-5: ночь (20:00-06:00) — danger-time: ночью волки подходят к игроку.</summary>
    public static bool IsNight { get; private set; }

    /// <summary>T-001: счётчик игровых суток (инкремент при полночи; 1 — первый день).</summary>
    public static int DayCount { get; private set; } = 1;

    /// <summary>T-004: принудительно сменить сутки (для тестов жалованья спутников).</summary>
    public static void ForceNewDay() { DayCount++; }
    public float StormIntensity => _stormActive ? 1f : 0f;

    /// <summary>Солнце задаётся явно из GameBootstrap (D-03: FindObjectOfType<Light>
    /// мог выбрать точечный свет костра лагеря вместо направленного солнца).</summary>
    public static Light SunOverride;

    private void Start()
    {
        Instance = this;

        // Скрытый флаг -night: начать ночью (скриншоты и самопроверки ночных систем)
        foreach (var arg in System.Environment.GetCommandLineArgs())
            if (arg == "-night") _timeOfDay = 22f;

        _sun = SunOverride;
        if (_sun == null)
        {
            // Запасной вариант: ищем именно НАПРАВЛЕННЫЙ свет (не костёр)
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { _sun = l; break; }
        }
        if (_sun == null)
        {
            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            _sun = lightGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
        }
        SetupDustParticles();
    }

    private void Update()
    {
        float dt = Time.deltaTime * timeScale;
        _timeOfDay += (dt / dayLengthSeconds) * 24f;
        if (_timeOfDay >= 24f) { _timeOfDay -= 24f; DayCount++; } // T-001: новые сутки
        IsNight = _timeOfDay < 6f || _timeOfDay > 20f;

        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _player = p.transform;
        }

        // Пылевые частицы следуют за игроком, иначе буря привязана к точке спавна
        if (_dustGo != null && _player != null)
            _dustGo.transform.position = _player.position + Vector3.up * 6f;

        UpdateLighting();
        UpdateStorm();
    }

    private void UpdateLighting()
    {
        // Плавный переход день/ночь (рассвет 5-7, закат 17-19)
        float t = GetDayNightT();
        Color sunColor = Color.Lerp(sunColorNight, sunColorDay, t);
        float intensity = Mathf.Lerp(sunIntensityNight, sunIntensityDay, t);

        if (_sun != null)
        {
            _sun.color = sunColor;
            _sun.intensity = intensity * (1f - StormIntensity * 0.7f);
        }

        // Туман и небо
        Color fogColor = Color.Lerp(fogColorNight, fogColorDay, t);
        float fogStart = Mathf.Lerp(fogStartNight, fogStartDay, t);
        float fogEnd = Mathf.Lerp(fogEndNight, fogEndDay, t);

        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = fogStart * (1f - StormIntensity * 0.5f);
        RenderSettings.fogEndDistance = fogEnd * (1f - StormIntensity * 0.6f);

        // M32: трёхцветный ambient (небо/горизонт/земля) — объём в тенях и на склонах
        float stormMul = 1f - StormIntensity * 0.3f;
        Color skyAmb = Color.Lerp(new Color(0.08f, 0.11f, 0.20f), new Color(0.45f, 0.55f, 0.68f), t) * stormMul;
        Color eqAmb = Color.Lerp(new Color(0.10f, 0.12f, 0.17f), new Color(0.55f, 0.49f, 0.40f), t) * stormMul;
        Color grAmb = Color.Lerp(new Color(0.04f, 0.04f, 0.06f), new Color(0.28f, 0.25f, 0.20f), t) * stormMul;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyAmb;
        RenderSettings.ambientEquatorColor = eqAmb;
        RenderSettings.ambientGroundColor = grAmb;
        RenderSettings.ambientLight = eqAmb * 0.8f;

        // Небо и облака тонироваются ночью (шейдер Sky умножает _Color на вершинный цвет)
        Color skyTint = Color.Lerp(new Color(0.16f, 0.20f, 0.34f), Color.white, t);
        if (SkyAndClouds.SkyMat != null)
        {
            SkyAndClouds.SkyMat.color = skyTint;
            Vector3 toSun = _sun != null ? -_sun.transform.forward : Vector3.up;
            SkyAndClouds.SkyMat.SetVector("_SunDir", new Vector4(toSun.x, toSun.y, toSun.z, 0f));
            Color sunSky = Color.Lerp(new Color(0.55f, 0.66f, 0.92f), new Color(1f, 0.88f, 0.62f), t);
            sunSky.a = Mathf.Lerp(0.35f, 1f, t) * (1f - StormIntensity * 0.6f);
            SkyAndClouds.SkyMat.SetColor("_SunColor", sunSky);
            SkyAndClouds.SkyMat.SetFloat("_Stars", Mathf.Clamp01(1f - t * 1.4f) * (1f - StormIntensity * 0.7f));
        }
        if (SkyAndClouds.CloudMat != null) SkyAndClouds.CloudMat.color = Color.Lerp(new Color(0.30f, 0.34f, 0.48f), Color.white, t);

        // M37: глобальная сила ветра для травы (в пыльную бурю качается сильнее)
        Shader.SetGlobalFloat("_KLWind", 1f + StormIntensity * 1.5f);
        // M38: ночная яркость окон/фонарей (0 день .. 1 ночь) для Emissive.shader
        Shader.SetGlobalFloat("_KLNight", Mathf.Clamp01(1f - t * 1.15f));
    }

    private float GetDayNightT()
    {
        // 0 = ночь, 1 = день; плавные сумерки
        if (_timeOfDay < 5f || _timeOfDay > 19f) return 0f;
        if (_timeOfDay < 7f) return (_timeOfDay - 5f) / 2f;
        if (_timeOfDay > 17f) return (19f - _timeOfDay) / 2f;
        return 1f;
    }

    private void UpdateStorm()
    {
        _stormCooldownTimer -= Time.deltaTime;

        if (_stormActive)
        {
            _stormTimer -= Time.deltaTime;
            if (_stormTimer <= 0f)
            {
                _stormActive = false;
                _stormCooldownTimer = stormCooldown;
                if (_dustParticles != null) _dustParticles.Stop();
                ControlsHint.Notice("Буря утихла");
                Debug.Log("[Storm] буря утихла: обнаружение ×1.0");
            }
        }
        else if (_stormCooldownTimer <= 0f && Random.value < stormChancePerMinute * (Time.deltaTime / 60f))
        {
            StartStorm();
        }
    }

    private void StartStorm()
    {
        _stormActive = true;
        _stormTimer = stormDuration;
        ControlsHint.Notice("Надвигается пыльная буря — видимость падает");
        Debug.Log("[Storm] буря: обнаружение ×0.6");

        // T-002: буря повышает дефицит ресурсов в регионе (торговля между регионами выгоднее)
        string[] scarceRes = { "железо", "ткань", "верёвка" };
        foreach (var res in scarceRes)
        {
            float cur = Trader.GetScarcity(res);
            Trader.SetScarcity(res, Mathf.Min(cur * 1.2f, 3f));
        }
        Debug.Log("[T-002] буря: дефицит ресурсов повышен");

        if (_dustParticles != null) _dustParticles.Play();
    }

    private void SetupDustParticles()
    {
        var go = new GameObject("DustParticles");
        go.transform.position = new Vector3(0f, 5f, 0f);
        _dustGo = go;
        _dustParticles = go.AddComponent<ParticleSystem>();
        // Материал частиц из Resources: иначе в билде пыль рисуется розовыми квадратами
        _dustParticles.GetComponent<ParticleSystemRenderer>().sharedMaterial = GameShaders.SoftParticleMaterial();
        var main = _dustParticles.main;
        main.startColor = new Color(0.7f, 0.6f, 0.4f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
        main.startLifetime = 8f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.maxParticles = 500;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = _dustParticles.emission;
        emission.rateOverTime = 100f;

        var shape = _dustParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(80f, 20f, 80f);

        _dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}