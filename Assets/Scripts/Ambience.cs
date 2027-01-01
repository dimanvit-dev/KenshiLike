using UnityEngine;

/// <summary>
/// M41: атмосфера пустоши без внешних ассетов — ветер, низкий дрон, слой тревоги,
/// ночной стрекот, шум дождя (синхронизирован с Weather) и редкие раскаты грома.
/// Клипы генерируются детерминированным шумом с фильтрами и кроссфейдом (без щелчка).
/// </summary>
public class Ambience : MonoBehaviour
{
    private const int Rate = 44100;

    [Header("Громкости")]
    [SerializeField] private float windVolume = 0.30f;
    [SerializeField] private float droneVolume = 0.14f;
    [SerializeField] private float battleVolume = 0.30f;
    [SerializeField] private float nightVolume = 0.12f;
    [SerializeField] private float rainVolume = 0.24f;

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

    private void Awake()
    {
        _wind = CreateLoop("AmbienceWind", MakeWindClip(8f), windVolume);
        _drone = CreateLoop("AmbienceDrone", MakeDroneClip(8f), droneVolume);
        _battle = CreateLoop("AmbienceBattle", MakeBattleClip(2f), 0f);
        _night = CreateLoop("AmbienceNight", MakeNightClip(6f), 0f);
        _rain = CreateLoop("AmbienceRain", MakeRainClip(6f), 0f);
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
        if (_wind != null) _wind.volume = Mathf.Lerp(_wind.volume, windVolume * (1f + storm * 1.4f), 0.2f);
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
                GameAudio.Play2D(GameAudio.Thunder, 0.32f + (float)_rng.NextDouble() * 0.18f, 0.85f + (float)_rng.NextDouble() * 0.25f);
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

    private static AudioClip MakeWindClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        var rng = new System.Random(8101);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.025f;
            lp2 += (lp - lp2) * 0.08f;
            float gust = 0.52f + 0.48f * Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.13f + 1.3f);
            float whistle = Mathf.Sin(2f * Mathf.PI * 290f * t + Mathf.Sin(t * 0.5f) * 2f) * 0.045f * gust;
            data[i] = Mathf.Clamp((lp2 * 4.2f + lp * 0.8f) * gust + whistle, -1f, 1f) * 0.58f;
        }
        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceWindClip", data);
    }

    private static AudioClip MakeDroneClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float a = Mathf.Sin(2f * Mathf.PI * 55f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 82.4f * t + 0.7f) * 0.55f;
            float c = Mathf.Sin(2f * Mathf.PI * 27.5f * t) * 0.45f;
            float d = Mathf.Sin(2f * Mathf.PI * 110.4f * t) * 0.12f;
            float pulse = 0.68f + 0.32f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
            data[i] = (a + b + c + d) * 0.22f * pulse;
        }
        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceDroneClip", data);
    }

    private static AudioClip MakeBattleClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        var rng = new System.Random(8102);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float s = Beat(t, 0.00f, rng) + Beat(t, 0.28f, rng) * 0.68f;
            data[i] = Mathf.Clamp(s, -1f, 1f);
        }
        return MakeClip("AmbienceBattleClip", data);
    }

    private static float Beat(float t, float start, System.Random rng)
    {
        float dt = t - start;
        if (dt < 0f || dt > 0.25f) return 0f;
        float env = Mathf.Clamp01(dt / 0.008f) * Mathf.Exp(-dt * 20f);
        float n = (float)(rng.NextDouble() * 2.0 - 1.0);
        return (Mathf.Sin(2f * Mathf.PI * 48f * dt) * 0.75f + Mathf.Sin(2f * Mathf.PI * 96f * dt) * 0.2f + n * 0.12f) * env;
    }

    private static AudioClip MakeNightClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        var rng = new System.Random(9091);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.03f;
            float chirpPhase = t % 1.1f;
            float chirp = 0f;
            if (chirpPhase < 0.36f)
            {
                float pulse = Mathf.Sin(2f * Mathf.PI * 28f * chirpPhase);
                if (pulse > 0.3f) chirp = (Mathf.Sin(2f * Mathf.PI * 4300f * t) + Mathf.Sin(2f * Mathf.PI * 6450f * t) * 0.35f) * 0.10f * (0.5f + 0.5f * (chirpPhase / 0.36f));
            }
            data[i] = Mathf.Clamp(lp * 0.45f + chirp, -1f, 1f) * 0.55f;
        }
        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceNightClip", data);
    }

    /// <summary>M41: шум дождя — отфильтрованный шум с каплями и мягкой модуляцией.</summary>
    private static AudioClip MakeRainClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        var rng = new System.Random(9123);
        float lp = 0f, hp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.35f;
            hp += (lp - hp) * 0.02f;
            float drops = rng.NextDouble() < 0.004 ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f : 0f;
            float swell = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.17f * t + 0.5f);
            data[i] = Mathf.Clamp(((lp - hp) * 0.55f + drops) * swell, -1f, 1f) * 0.6f;
        }
        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceRainClip", data);
    }

    private static void CrossfadeLoop(float[] data, int fade)
    {
        fade = Mathf.Min(fade, data.Length / 4);
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            data[i] = Mathf.Lerp(data[i], data[data.Length - fade + i], k * 0.5f);
        }
    }

    private static AudioClip MakeClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
