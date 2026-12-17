using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный звук без внешних ассетов: клипы генерируются в PCM-буферах
/// (шаги, удары, свист клинка, парирование, вой и рык волков, лук, робот, огонь, монеты).
/// M29: PlayAt — пространственный 3D-звук в точке мира (позиционное затухание и панорама),
/// новые клипы генерируются локальным System.Random, чтобы не сдвигать общий поток UnityEngine.Random,
/// плюс телеметрия (PlayedCount / CountOf / LastClipName) для самопроверок.
/// </summary>
public static class GameAudio
{
    private const int Rate = 44100;

    private static AudioClip _step, _hit, _howl, _thud, _swing;
    private static AudioClip _swingHeavy, _fleshHit, _parry, _death, _wolfYelp, _wolfGrowl, _bowShot, _robotZap, _coin, _fire;
    private static bool _init;

    private static readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
    public static int PlayedCount { get; private set; }
    public static string LastClipName { get; private set; } = "";

    private static float Rnd(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);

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

        // M29: дальше новые клипы — только локальный System.Random (детерминированно, без сдвига потока мира)
        var rngHeavy = new System.Random(7101);
        _swingHeavy = MakeClip("swing_heavy", 0.40f, (t, _) =>
        {
            // тяжёлый замах: ниже, длиннее и плотнее обычного свиста
            float n = Rnd(rngHeavy);
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.40f)), 1.4f);
            float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(560f, 190f, t / 0.40f) * t) * 0.30f;
            float body = Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.15f;
            return (n * 0.62f + tone + body) * env;
        });

        var rngFlesh = new System.Random(7102);
        _fleshHit = MakeClip("flesh_hit", 0.24f, (t, _) =>
        {
            // удар по плоти: глухой низкий удар + короткий сырой шлепок
            float n = Rnd(rngFlesh);
            return Mathf.Sin(2f * Mathf.PI * 78f * t) * Mathf.Exp(-t * 24f)
                 + Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t * 38f) * 0.45f
                 + n * Mathf.Exp(-t * 55f) * 0.45f;
        });

        var rngParry = new System.Random(7103);
        _parry = MakeClip("parry", 0.50f, (t, _) =>
        {
            // звон парирования: высокий чистый металлический звон с искрами
            float n = Rnd(rngParry);
            float ring = Mathf.Sin(2f * Mathf.PI * 1380f * t) * Mathf.Exp(-t * 9f)
                       + Mathf.Sin(2f * Mathf.PI * 2110f * t) * Mathf.Exp(-t * 11f) * 0.7f
                       + Mathf.Sin(2f * Mathf.PI * 3260f * t) * Mathf.Exp(-t * 15f) * 0.45f
                       + Mathf.Sin(2f * Mathf.PI * 4480f * t) * Mathf.Exp(-t * 20f) * 0.25f;
            return ring * 0.5f + n * Mathf.Exp(-t * 90f) * 0.55f;
        });

        var rngDeath = new System.Random(7104);
        _death = MakeClip("death", 0.55f, (t, _) =>
        {
            // предсмертный выдох: падающий хриплый тон + шум
            float n = Rnd(rngDeath);
            float f = Mathf.Lerp(230f, 85f, Mathf.Clamp01(t / 0.5f));
            float rough = 1f + 0.35f * Mathf.Sin(2f * Mathf.PI * 37f * t);
            float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.55f - t) / 0.25f);
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f * rough + n * 0.30f) * env;
        });

        var rngYelp = new System.Random(7105);
        _wolfYelp = MakeClip("wolf_yelp", 0.30f, (t, _) =>
        {
            // визг раненого волка: быстрый взлёт и спад частоты
            float f = t < 0.08f ? Mathf.Lerp(700f, 1450f, t / 0.08f) : Mathf.Lerp(1450f, 620f, (t - 0.08f) / 0.22f);
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((0.30f - t) / 0.14f);
            float n = Rnd(rngYelp);
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.75f + n * 0.15f) * env;
        });

        var rngGrowl = new System.Random(7106);
        _wolfGrowl = MakeClip("wolf_growl", 0.45f, (t, _) =>
        {
            // рык: низкий дрожащий тон с шумовым дыханием
            float n = Rnd(rngGrowl);
            float f = Mathf.Lerp(95f, 68f, t / 0.45f);
            float trem = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 28f * t);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.45f));
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + n * 0.35f) * trem * env;
        });

        var rngBow = new System.Random(7107);
        _bowShot = MakeClip("bow_shot", 0.28f, (t, _) =>
        {
            // тетива: короткий щелчок и низкий «дзынь» с затуханием
            float n = Rnd(rngBow);
            float pluck = Mathf.Sin(2f * Mathf.PI * 185f * t) * Mathf.Exp(-t * 22f)
                        + Mathf.Sin(2f * Mathf.PI * 370f * t) * Mathf.Exp(-t * 30f) * 0.4f;
            return pluck * 0.7f + n * Mathf.Exp(-t * 75f) * 0.55f;
        });

        var rngZap = new System.Random(7108);
        _robotZap = MakeClip("robot_zap", 0.28f, (t, _) =>
        {
            // разряд робота: жужжащий средний тон с дрожанием
            float n = Rnd(rngZap);
            float buzz = Mathf.Sin(2f * Mathf.PI * 330f * t) * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 60f * t));
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.28f - t) / 0.12f);
            return (buzz * 0.35f + n * 0.25f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.15f) * env;
        });

        var rngCoin = new System.Random(7109);
        _coin = MakeClip("coin", 0.22f, (t, _) =>
        {
            // звон монет: три высоких «дзынька»
            float env = Mathf.Exp(-t * 14f);
            return (Mathf.Sin(2f * Mathf.PI * 2350f * t) * 0.5f
                  + Mathf.Sin(2f * Mathf.PI * 3170f * t) * 0.35f
                  + Mathf.Sin(2f * Mathf.PI * 4100f * t) * 0.2f) * env;
        });

        var rngFire = new System.Random(7110);
        _fire = MakeClip("fire_crackle", 0.70f, (t, _) =>
        {
            // треск костра: низкий шум + редкие щелчки-искры
            float n = Rnd(rngFire);
            float pop = rngFire.NextDouble() < 0.012 ? Rnd(rngFire) * 1.3f : 0f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.70f));
            return (n * 0.14f + pop) * env;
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

    /// <summary>M29: сброс телеметрии (для самопроверок звука).</summary>
    public static void ResetTelemetry()
    {
        PlayedCount = 0;
        LastClipName = "";
        _counts.Clear();
    }

    /// <summary>M29: сколько раз проигран клип с таким именем (по телеметрии).</summary>
    public static int CountOf(string clipName)
    {
        int v;
        _counts.TryGetValue(clipName ?? "", out v);
        return v;
    }

    /// <summary>
    /// Играет клип в точке мира: пространственный 3D-звук (панорама и затухание до 90 м).
    /// Громкость — линейный множитель, pitch — высота тона.
    /// </summary>
    public static void PlayAt(Vector3 pos, AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;

        // M29: телеметрия — для самопроверок (учитываем и тогда, когда рядом нет камеры/слушателя)
        PlayedCount++;
        int count;
        _counts.TryGetValue(clip.name, out count);
        _counts[clip.name] = count + 1;
        LastClipName = clip.name;

        var cam = Camera.main;
        if (cam == null) return;

        float d = Vector3.Distance(pos, cam.transform.position);
        if (d > 90f) return;

        var go = new GameObject("Sfx");
        go.transform.position = pos;
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        // M29: источник в точке мира — 3D-панорама и линейное затухание с дистанцией
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 3f;
        src.maxDistance = 90f;
        src.dopplerLevel = 0f;
        src.spread = 25f;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.PlayOneShot(clip);
        Object.Destroy(go, clip.length / Mathf.Max(0.5f, src.pitch) + 0.5f);
    }

    public static AudioClip Step => _step;
    public static AudioClip Hit => _hit;
    public static AudioClip Thud => _thud;
    public static AudioClip Howl => _howl;
    public static AudioClip Swing => _swing;
    // M29: новые процедурные клипы
    public static AudioClip SwingHeavy => _swingHeavy;
    public static AudioClip FleshHit => _fleshHit;
    public static AudioClip Parry => _parry;
    public static AudioClip Death => _death;
    public static AudioClip WolfYelp => _wolfYelp;
    public static AudioClip WolfGrowl => _wolfGrowl;
    public static AudioClip BowShot => _bowShot;
    public static AudioClip RobotZap => _robotZap;
    public static AudioClip Coin => _coin;
    public static AudioClip Fire => _fire;
}
