using UnityEngine;

/// <summary>
/// Атмосфера пустоши: процедурный эмбиент без внешних ассетов — ветер, низкий дрон
/// и слой «тревоги», который поднимается, когда враждебный NPC рядом.
/// Клипы генерируются в PCM и зациклены кроссфейдом, поэтому швы не слышны.
/// Громкость ветра реагирует на пыльную бурю (DayNightCycle), если система подключена.
/// </summary>
public class Ambience : MonoBehaviour
{
    private const int Rate = 44100;

    [Header("Громкости")]
    [SerializeField] private float windVolume = 0.30f;
    [SerializeField] private float droneVolume = 0.14f;
    [SerializeField] private float battleVolume = 0.30f;
    [SerializeField] private float nightVolume = 0.12f;  // M29: ночной слой (сверчки/стрекот)

    [Header("Тревога")]
    [SerializeField] private float threatRadius = 26f;   // с этой дистанции начинается бой
    [SerializeField] private float threatSmoothing = 1.5f;

    private AudioSource _wind, _drone, _battle, _night;
    private float _scanTimer;
    private float _threat;
    private DayNightCycle _dayNight;

    /// <summary>0 — тихо, 1 — рядом враг (используется HUD/другими системами).</summary>
    public static float ThreatLevel { get; private set; }

    private void Awake()
    {
        _wind = CreateLoop("AmbienceWind", MakeWindClip(8f), windVolume);
        _drone = CreateLoop("AmbienceDrone", MakeDroneClip(8f), droneVolume);
        _battle = CreateLoop("AmbienceBattle", MakeBattleClip(2f), 0f);
        _night = CreateLoop("AmbienceNight", MakeNightClip(6f), 0f); // M29: ночной слой появляется с темнотой
    }

    private AudioSource CreateLoop(string name, AudioClip clip, float volume)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;      // эмбиент не позиционный
        src.volume = volume;
        src.Play();
        return src;
    }

    private void Update()
    {
        _scanTimer -= Time.deltaTime;
        if (_scanTimer > 0f) return;
        _scanTimer = 0.5f;

        float nearest = NearestHostileDistance();
        float target = nearest >= threatRadius ? 0f : 1f - nearest / threatRadius;
        _threat = Mathf.MoveTowards(_threat, target, Time.deltaTime * threatSmoothing);
        ThreatLevel = _threat;
        if (_battle != null) _battle.volume = battleVolume * _threat;

        // Пыльная буря усиливает ветер
        if (_dayNight == null) _dayNight = FindObjectOfType<DayNightCycle>();
        float storm = _dayNight != null && _dayNight.IsStorm ? 1f : 0f;
        if (_wind != null) _wind.volume = Mathf.Lerp(_wind.volume, windVolume * (1f + storm * 1.4f), 0.2f);
        // M29: ночью просыпается стрекот сверчков, днём стихает
        if (_night != null) _night.volume = Mathf.Lerp(_night.volume, DayNightCycle.IsNight ? nightVolume : 0f, 0.15f);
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

    // ----- Процедурная генерация -----

    /// <summary>Ветер: белый шум, сглаженный однополюсным фильтром, с медленными порывами.</summary>
    private static AudioClip MakeWindClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        float lp = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = Random.value * 2f - 1f;
            lp += (noise - lp) * 0.02f;                       // срез высоких -> гул ветра
            float gust = 0.55f + 0.45f * Mathf.Sin(t * 0.37f) * Mathf.Sin(t * 0.13f + 1.3f);
            float whistle = Mathf.Sin(2f * Mathf.PI * 320f * t) * 0.05f * gust;
            data[i] = Mathf.Clamp(lp * 3.6f * gust + whistle, -1f, 1f) * 0.55f;
        }

        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceWindClip", data);
    }

    /// <summary>Низкий дрон: квинта 55/82.5 Гц с детюном и медленной пульсацией.</summary>
    private static AudioClip MakeDroneClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float a = Mathf.Sin(2f * Mathf.PI * 55f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 82f * t + 0.7f) * 0.6f;
            float c = Mathf.Sin(2f * Mathf.PI * 27.5f * t) * 0.4f;
            float pulse = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
            data[i] = (a + b + c) * 0.22f * pulse;
        }

        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceDroneClip", data);
    }

    /// <summary>Тревога: сердцебиение 60 уд/мин — два низких удара в секунду.</summary>
    private static AudioClip MakeBattleClip(float seconds)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float s = 0f;
            s += Beat(t, 0.00f);
            s += Beat(t, 0.28f) * 0.7f;
            data[i] = Mathf.Clamp(s, -1f, 1f);
        }

        return MakeClip("AmbienceBattleClip", data);
    }

    private static float Beat(float t, float start)
    {
        float dt = t - start;
        if (dt < 0f || dt > 0.25f) return 0f;
        float env = Mathf.Exp(-dt * 22f);
        return (Mathf.Sin(2f * Mathf.PI * 48f * dt) * 0.8f + (Random.value * 2f - 1f) * 0.15f) * env;
    }

    /// <summary>M29: ночной слой — стрекот сверчков и тихий ночной ветер (локальный System.Random, детерминированно).</summary>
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
                if (pulse > 0.3f)
                    chirp = Mathf.Sin(2f * Mathf.PI * 4300f * t) * 0.12f * (0.5f + 0.5f * (chirpPhase / 0.36f));
            }
            data[i] = Mathf.Clamp(lp * 0.5f + chirp, -1f, 1f) * 0.55f;
        }

        CrossfadeLoop(data, Rate / 2);
        return MakeClip("AmbienceNightClip", data);
    }

    /// <summary>Кроссфейд хвоста в начало: петля без щелчка.</summary>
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
