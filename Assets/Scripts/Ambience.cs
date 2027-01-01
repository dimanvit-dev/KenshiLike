using UnityEngine;

/// <summary>
/// M41/M44/M45: атмосфера пустоши без внешних ассетов — ветер, низкий дрон, слой тревоги,
/// ночной стрекот, шум дождя (синхронизирован с Weather) и редкие раскаты грома.
/// M45 (без «треска»): только плавные тональные компоненты и сильно сглаженный
/// низкочастотный шум (без шипящего 3 кГц шума и резких капель-импульсов),
/// бесшовная петля (равномощный кроссфейд хвоста с началом), низкие громкости слоёв
/// (сумма с запасом ниже 0 dBFS) и нормализация петель до 0.60.
/// </summary>
public class Ambience : MonoBehaviour
{
    private const int Rate = 44100;

    [Header("Громкости")]
    [SerializeField] private float windVolume = 0.16f;
    [SerializeField] private float droneVolume = 0.07f;
    [SerializeField] private float battleVolume = 0.16f;
    [SerializeField] private float nightVolume = 0.06f;
    [SerializeField] private float rainVolume = 0.10f;

    [Header("Тревога")]
    [SerializeField] private float threatRadius = 26f;
    [SerializeField] private float threatSmoothing = 1.5f;

    private AudioSource _wind, _drone, _battle, _night, _rain;
    private float _scanTimer;
    private float _threat;
    private float _thunderTimer = 12f;
    private DayNightCycle _dayNight;
    private readonly System.Random _rng = new System.Random(5151);

    public static float ThreatLevel { get; private set; }

    private static float Soft(float v) => v / (1f + Mathf.Abs(v) * 0.40f);

    private void Awake()
    {
        // Ветер — глубокий рокот (~40–160 Гц) с медленными порывами и тихим тональным свистом.
        var rngW = new System.Random(8101); float w1 = 0f, w2 = 0f;
        _wind = CreateLoop("AmbienceWind", MakeLoopClip("AmbienceWindClip", 8f, t =>
        {
            float n = (float)(rngW.NextDouble() * 2.0 - 1.0);
            w1 += (n - w1) * 0.008f;   // ~56 Гц рокот
            w2 += (w1 - w2) * 0.05f;   // ~350 Гц мягкий шорох
            float gust = 0.60f + 0.40f * Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.13f + 1.3f);
            float whistle = Mathf.Sin(2f * Mathf.PI * 240f * t + Mathf.Sin(t * 0.5f) * 1.5f) * 0.035f;
            return Soft(w1 * 4.2f + w2 * 1.4f + whistle) * (0.55f + 0.45f * gust);
        }), windVolume);

        _drone = CreateLoop("AmbienceDrone", MakeLoopClip("AmbienceDroneClip", 8f, DroneSample), droneVolume);
        _battle = CreateLoop("AmbienceBattle", MakeLoopClip("AmbienceBattleClip", 2f, BattleSample, 0.5f), 0f);

        // Ночь — очень тихий низкий фон + мягкие трели (петля кратна 1.1 с)
        var rngN = new System.Random(9091); float n1 = 0f;
        _night = CreateLoop("AmbienceNight", MakeLoopClip("AmbienceNightClip", 6.6f, t =>
        {
            float n = (float)(rngN.NextDouble() * 2.0 - 1.0);
            n1 += (n - n1) * 0.012f;
            float chirpPhase = Mathf.Repeat(t, 1.1f);
            float chirp = 0f;
            if (chirpPhase < 0.30f)
            {
                float k = chirpPhase / 0.30f;
                float pulse = Mathf.Sin(Mathf.PI * k);
                pulse *= pulse;   // мягкая огибающая без щелчков
                float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 22f * chirpPhase);
                chirp = Mathf.Sin(2f * Mathf.PI * 3100f * t) * 0.10f * pulse * trem;
            }
            return Soft(n1 * 3.0f + chirp) * 0.7f;
        }, 0.75f), 0f);

        // Дождь — мягкий сглаженный шум (~0.6–1.2 кГц), без резких капель-щелчков
        var rngR = new System.Random(9123); float r1 = 0f, r2 = 0f, r3 = 0f;
        _rain = CreateLoop("AmbienceRain", MakeLoopClip("AmbienceRainClip", 6.75f, t =>
        {
            float n = (float)(rngR.NextDouble() * 2.0 - 1.0);
            r1 += (n - r1) * 0.10f;    // первый срез
            r2 += (r1 - r2) * 0.16f;   // второй срез — мягкое шипение дождя
            r3 += (n - r3) * 0.012f;   // низкое «дыхание» ливня
            float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.17f * t + 0.5f);
            float drips = Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.05f * (0.5f + 0.5f * Mathf.Sin(t * 2.3f)) * (0.5f + 0.5f * Mathf.Sin(t * 0.7f + 1.1f));
            return Soft((r2 * 1.50f + r3 * 2.2f + drips) * swell) * 0.9f;
        }, 0.75f), 0f);
    }

    private AudioSource CreateLoop(string name, AudioClip clip, float volume)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = volume;
        src.Play();
        return src;
    }

    private void Update()
    {
        _scanTimer -= Time.deltaTime;
        if (_scanTimer > 0f) return;
        float step = 0.5f;
        _scanTimer = 0.5f;

        float nearest = NearestHostileDistance();
        float target = nearest >= threatRadius ? 0f : 1f - nearest / threatRadius;
        _threat = Mathf.MoveTowards(_threat, target, step * threatSmoothing);
        ThreatLevel = _threat;
        if (_battle != null) _battle.volume = battleVolume * _threat;

        if (_dayNight == null) _dayNight = FindObjectOfType<DayNightCycle>();
        float storm = _dayNight != null && _dayNight.IsStorm ? 1f : 0f;
        if (_wind != null) _wind.volume = Mathf.Lerp(_wind.volume, windVolume * (1f + storm * 0.8f), 0.2f);
        if (_night != null) _night.volume = Mathf.Lerp(_night.volume, DayNightCycle.IsNight ? nightVolume : 0f, 0.15f);

        // M41: дождь и далёкий гром синхронизированы с погодой
        bool rain = Weather.Current == Weather.Kind.Rain;
        if (_rain != null) _rain.volume = Mathf.Lerp(_rain.volume, rain ? rainVolume : 0f, 0.25f);
        if (rain)
        {
            _thunderTimer -= step;
            if (_thunderTimer <= 0f)
            {
                _thunderTimer = 9f + (float)_rng.NextDouble() * 14f;
                GameAudio.Play2D(GameAudio.Thunder, 0.30f + (float)_rng.NextDouble() * 0.16f, 0.85f + (float)_rng.NextDouble() * 0.25f);
            }
        }
    }

    private static float NearestHostileDistance()
    {
        var player = GameObject.Find("Player");
        if (player == null) return 999f;
        Vector3 p = player.transform.position;
        float best = 999f;
        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead || !bandit.Hostile) continue;
            best = Mathf.Min(best, Flat(p, bandit.transform.position));
        }
        foreach (var wolf in FindObjectsOfType<Wolf>())
        {
            if (wolf.IsDead) continue;
            best = Mathf.Min(best, Flat(p, wolf.transform.position));
        }
        return best;
    }

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // --- M44/M45: тональные/сглаженные генераторы петель ---

    private static float DroneSample(float t)
    {
        float a = Mathf.Sin(2f * Mathf.PI * 55f * t);
        float b = Mathf.Sin(2f * Mathf.PI * 82.4f * t + 0.7f) * 0.50f;
        float c = Mathf.Sin(2f * Mathf.PI * 41.2f * t) * 0.30f;
        float d = Mathf.Sin(2f * Mathf.PI * 110.4f * t) * 0.08f;
        float pulse = 0.70f + 0.30f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
        return (a + b + c + d) * 0.22f * pulse;
    }

    private static float BattleSample(float t)
    {
        float s = Beat(t, 0.00f) + Beat(t, 0.28f) * 0.68f;
        return Soft(s) * 0.8f;
    }

    private static float Beat(float t, float start)
    {
        // периодический повтор каждые 0.5 с (петля 2 с — 4 удара, шов чистый), только синусы
        float phase = Mathf.Repeat(t - start, 0.5f);
        if (phase > 0.25f) return 0f;
        float shot = Mathf.Clamp01(phase / 0.012f);
        float env = shot * shot * Mathf.Exp(-phase * 18f);
        return (Mathf.Sin(2f * Mathf.PI * 52f * phase) * 0.75f + Mathf.Sin(2f * Mathf.PI * 104f * phase) * 0.18f) * env;
    }

    /// <summary>
    /// M44: бесшовная петля — генерируем чуть больше длины (len + fade) и равномощно
    /// смешиваем хвост с началом, чтобы на стыке не было щелчка.
    /// </summary>
    private static AudioClip MakeLoopClip(string name, float seconds, System.Func<float, float> gen, float fadeSeconds = 1f)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        int fade = Mathf.Clamp(Mathf.CeilToInt(fadeSeconds * Rate), 1, len / 3);
        int total = len + fade;
        var src = new float[total];
        for (int i = 0; i < total; i++) src[i] = gen(i / (float)Rate);

        var data = new float[len];
        float peak = 0.0001f;
        for (int i = 0; i < len; i++)
        {
            float v;
            if (i < fade)
            {
                float k = i / (float)fade;
                v = src[i] * k + src[len + i] * (1f - k);
            }
            else
            {
                v = src[i];
            }
            data[i] = v;
            float a = Mathf.Abs(v);
            if (a > peak) peak = a;
        }
        // M45: умеренная громкость петли (0.60) — сумма слоёв не перегружает мастер-шину
        float norm = 0.60f / peak;
        for (int i = 0; i < len; i++) data[i] = Mathf.Clamp(data[i] * norm, -1f, 1f);

        var clip = AudioClip.Create(name, len, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
