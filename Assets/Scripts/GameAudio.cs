using UnityEngine;

/// <summary>
/// Процедурный звук без внешних ассетов: клипы генерируются в PCM-буферах
/// (шаги, удары, вой волков). PlayOneShot через временные AudioSource в точке.
/// </summary>
public static class GameAudio
{
    private const int Rate = 44100;

    private static AudioClip _step, _hit, _howl, _thud, _swing;
    private static bool _init;

    public static void EnsureInit()
    {
        if (_init) return;
        _init = true;

        _step = MakeClip("step", 0.16f, (t, _) =>
        {
            // глухой удар подошвы: низкий синус + шумовой щелчок
            float n = Random.value * 2f - 1f;
            return Mathf.Sin(2f * Mathf.PI * 85f * t) * Mathf.Exp(-t * 35f)
                 + n * Mathf.Exp(-t * 60f) * 0.35f;
        });

        _hit = MakeClip("hit", 0.30f, (t, _) =>
        {
            // металлический лязг: несколько затухающих синусов + шум
            float n = Random.value * 2f - 1f;
            return (Mathf.Sin(2f * Mathf.PI * 260f * t)
                  + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.5f
                  + Mathf.Sin(2f * Mathf.PI * 910f * t) * 0.25f) * Mathf.Exp(-t * 18f)
                 + n * Mathf.Exp(-t * 40f) * 0.4f;
        });

        _thud = MakeClip("thud", 0.5f, (t, _) =>
        {
            // тяжёлый удар тела о землю
            float n = Random.value * 2f - 1f;
            return Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-t * 12f)
                 + Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 20f) * 0.4f
                 + n * Mathf.Exp(-t * 25f) * 0.2f;
        });

        _howl = MakeClip("howl", 1.4f, (t, _) =>
        {
            // вой: glide 500->280 Гц с вибрато и огибающей
            float glide = Mathf.Lerp(500f, 280f, Mathf.Clamp01(t / 0.4f));
            float vib = Mathf.Sin(2f * Mathf.PI * 6f * t) * 22f;
            float phase = 2f * Mathf.PI * (glide + vib) * t;
            float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((1.4f - t) / 0.35f);
            return Mathf.Sin(phase) * env * 0.8f;
        });

        _swing = MakeClip("swing", 0.26f, (t, _) =>
        {
            // свист клинка: шум с огибающей-«волной» и тональным призвуком
            float n = Random.value * 2f - 1f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.26f));
            float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(900f, 420f, t / 0.26f) * t) * 0.18f;
            return (n * 0.55f + tone) * env;
        });

        Settings.Load();
        AudioListener.volume = Settings.MasterVolume;
    }

    private delegate float Sample(float t, int i);

    private static AudioClip MakeClip(string name, float seconds, Sample gen)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        for (int i = 0; i < len; i++)
            data[i] = Mathf.Clamp(gen(i / (float)Rate, i), -1f, 1f) * 0.9f;

        var clip = AudioClip.Create(name, len, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Играет клип в точке мира; громкость падает с дистанцией.</summary>
    public static void PlayAt(Vector3 pos, AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;

        var cam = Camera.main;
        if (cam == null) return;

        float d = Vector3.Distance(pos, cam.transform.position);
        if (d > 90f) return;

        var go = new GameObject("Sfx");
        go.transform.position = pos;
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.volume = volume * Mathf.Clamp01(1f - d / 90f);
        src.pitch = pitch;
        src.PlayOneShot(clip);
        Object.Destroy(go, clip.length + 0.5f);
    }

    public static AudioClip Step => _step;
    public static AudioClip Hit => _hit;
    public static AudioClip Thud => _thud;
    public static AudioClip Howl => _howl;
    public static AudioClip Swing => _swing;
}