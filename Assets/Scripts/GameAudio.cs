using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный звук без внешних ассетов. M41: плотный синтез, шаги по поверхностям,
/// UI/бой/лечение/крафт, 2D-звуки и 3D-PlayAt. M44: мягкий синтез без клиппинга.
/// M45: против «треска» — почти без широкополосного шума (только узкополосные
/// отфильтрованные компоненты и тональные моды), мягкий срез верха, нормализация
/// до 0.62 (запас по громкости в миксе), пул из 24 переиспользуемых AudioSource
/// вместо создания/удаления объектов на каждый звук (меньше нагрузки на аудиопоток).
/// Имена клипов сохранены для телеметрии самопроверок (-enemysfx, -worldsfxtest).
/// </summary>
public static class GameAudio
{
    private const int Rate = 44100;
    private const int PoolSize = 24;

    private static AudioClip _step, _hit, _howl, _thud, _swing;
    private static AudioClip _swingHeavy, _fleshHit, _parry, _death, _wolfYelp, _wolfGrowl, _bowShot, _robotZap, _coin, _fire;
    private static AudioClip _stepGrass, _stepSand, _stepStone, _stepWater, _stepWood;
    private static AudioClip _block, _hurt, _dodge, _jump, _land, _eat, _heal, _craft, _pickup, _uiOpen, _uiClose, _levelUp, _questDone, _thunder;
    private static bool _init;
    private static int _stepCounter;

    // M45: пул голосов — переиспользуемые AudioSource без GameObject/GC на каждый звук
    private static AudioSource[] _pool;
    private static int _poolNext;
    private static Transform _poolRoot;

    private static readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
    public static int PlayedCount { get; private set; }
    public static string LastClipName { get; private set; } = "";

    private static float Rnd(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);
    private static float Mode(float t, float freq, float decay) => Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * decay);
    // Мягкое ограничение вместо жёсткого клиппинга: никаких плоских верхушек
    private static float Soft(float v) => v / (1f + Mathf.Abs(v) * 0.45f);

    public static void EnsureInit()
    {
        if (_init) return;
        _init = true;

        // --- Шаги: мягкий удар + низкочастотный отфильтрованный шум (без шипения и щелчков) ---
        var rngStep = new System.Random(101);
        float lp = 0f;
        _step = MakeClip("step", 0.18f, (t, _) =>
        {
            float n = Rnd(rngStep); lp += (n - lp) * 0.06f;
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 26f);
            return (Mode(t, 72f, 30f) * 0.85f + Mode(t, 144f, 42f) * 0.18f + lp * 0.60f) * env;
        });
        var rngG = new System.Random(102); float lpG = 0f;
        _stepGrass = MakeClip("step_grass", 0.20f, (t, _) =>
        {
            float n = Rnd(rngG); lpG += (n - lpG) * 0.045f;
            float env = Mathf.Clamp01(t / 0.025f) * Mathf.Exp(-t * 17f);
            return (lpG * 1.25f + Mode(t, 66f, 32f) * 0.30f) * env;
        });
        var rngS = new System.Random(103); float lpS = 0f;
        _stepSand = MakeClip("step_sand", 0.22f, (t, _) =>
        {
            float n = Rnd(rngS); lpS += (n - lpS) * 0.05f;
            float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 15f);
            return (lpS * 1.35f + Mode(t, 78f, 34f) * 0.20f) * env;
        });
        var rngSt = new System.Random(104); float lpSt = 0f;
        _stepStone = MakeClip("step_stone", 0.20f, (t, _) =>
        {
            float n = Rnd(rngSt); lpSt += (n - lpSt) * 0.12f;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 26f);
            return (Mode(t, 118f, 38f) * 0.62f + Mode(t, 590f, 70f) * 0.16f + lpSt * 0.35f) * env;
        });
        var rngW = new System.Random(105); float lpW = 0f;
        _stepWater = MakeClip("step_water", 0.42f, (t, _) =>
        {
            float n = Rnd(rngW); lpW += (n - lpW) * 0.045f;
            float env = Mathf.Clamp01(t / 0.035f) * Mathf.Exp(-t * 8.5f);
            float splash = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 150f, Mathf.Clamp01(t / 0.35f)) * t) * 0.16f * Mathf.Exp(-t * 11f);
            return Soft((lpW * 1.5f + splash) * env);
        });
        var rngWd = new System.Random(106); float lpWd = 0f;
        _stepWood = MakeClip("step_wood", 0.24f, (t, _) =>
        {
            float n = Rnd(rngWd); lpWd += (n - lpWd) * 0.10f;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 22f);
            return (Mode(t, 168f, 32f) * 0.7f + Mode(t, 312f, 44f) * 0.32f + Mode(t, 505f, 60f) * 0.10f + lpWd * 0.22f) * env;
        });

        // --- Бой (тональные моды + узкополосный тик; без белого шума) ---
        var rngHit = new System.Random(201); float lpHit = 0f;
        _hit = MakeClip("hit", 0.46f, (t, _) =>
        {
            float n = Rnd(rngHit); lpHit += (n - lpHit) * 0.16f;
            float body = Mode(t, 210f, 24f) * 0.55f + Mode(t, 620f, 18f) * 0.30f + Mode(t, 1040f, 22f) * 0.20f
                       + Mode(t, 1560f, 30f) * 0.10f + Mode(t, 2340f, 50f) * 0.03f;
            float tick = lpHit * Mathf.Exp(-t * 70f) * 0.9f;
            float ring = (Mode(t, 640f, 10f) * 0.14f + Mode(t, 1320f, 16f) * 0.05f) * Mathf.Clamp01(1f - t / 0.46f);
            return Soft((body + tick + ring) * (1f - 0.35f * Mathf.Clamp01(t / 0.46f)));
        });
        var rngThud = new System.Random(202); float lpTh = 0f;
        _thud = MakeClip("thud", 0.60f, (t, _) =>
        {
            float n = Rnd(rngThud); lpTh += (n - lpTh) * 0.03f;
            float env = Mathf.Clamp01(t / 0.010f) * Mathf.Exp(-t * 11f);
            return Soft((Mode(t, 62f, 12f) * 0.9f + Mode(t, 104f, 18f) * 0.42f + Mode(t, 176f, 26f) * 0.14f + lpTh * 1.1f) * env);
        });
        _swing = MakeClip("swing", 0.30f, (t, _) =>
        {
            // свист клинка: плавный тон-свип + мягкая «подушка» из низкочастотного шума
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.30f)), 1.6f);
            float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 240f, Mathf.Clamp01(t / 0.30f)) * t) * 0.30f;
            float air = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 110f, Mathf.Clamp01(t / 0.30f)) * t) * 0.15f;
            return Soft((sweep + air) * env);
        });
        _swingHeavy = MakeClip("swing_heavy", 0.46f, (t, _) =>
        {
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.46f)), 1.3f);
            float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(360f, 130f, Mathf.Clamp01(t / 0.46f)) * t) * 0.50f;
            float body = Mathf.Sin(2f * Mathf.PI * 78f * t) * 0.28f * Mathf.Exp(-t * 4f);
            return Soft((sweep + body) * env);
        });
        var rngFlesh = new System.Random(205); float lpF = 0f;
        _fleshHit = MakeClip("flesh_hit", 0.28f, (t, _) =>
        {
            float n = Rnd(rngFlesh); lpF += (n - lpF) * 0.045f;
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 21f);
            return Soft((Mode(t, 72f, 24f) * 0.72f + Mode(t, 150f, 36f) * 0.38f + lpF * 1.15f) * env);
        });
        var rngBlock = new System.Random(206); float lpBl = 0f;
        _block = MakeClip("block", 0.28f, (t, _) =>
        {
            float n = Rnd(rngBlock); lpBl += (n - lpBl) * 0.14f;
            float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 21f);
            return Soft((Mode(t, 310f, 32f) * 0.58f + Mode(t, 760f, 48f) * 0.22f + Mode(t, 1420f, 70f) * 0.08f + lpBl * 0.45f) * env);
        });
        _parry = MakeClip("parry", 0.85f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 5.2f);
            float ring = Mode(t, 1240f, 5.0f) * 0.40f + Mode(t, 1860f, 6.5f) * 0.26f + Mode(t, 2480f, 9f) * 0.12f
                       + Mode(t, 3300f, 13f) * 0.05f;
            float shimmer = Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 0.05f * Mathf.Exp(-t * 5f);
            return Soft(ring * (0.88f + shimmer) * env);
        });
        var rngDeath = new System.Random(208); float lpD = 0f;
        _death = MakeClip("death", 0.72f, (t, _) =>
        {
            float n = Rnd(rngDeath); lpD += (n - lpD) * 0.04f;
            float f = Mathf.Lerp(235f, 78f, Mathf.Clamp01(t / 0.62f));
            float rough = 1f + 0.18f * Mathf.Sin(2f * Mathf.PI * 34f * t);
            float env = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.72f - t) / 0.30f);
            float voice = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.12f) * rough;
            return Soft((voice + lpD * 0.8f * Mathf.Exp(-t * 5f)) * env);
        });
        var rngHurt = new System.Random(209); float lpHu = 0f;
        _hurt = MakeClip("hurt", 0.32f, (t, _) =>
        {
            float n = Rnd(rngHurt); lpHu += (n - lpHu) * 0.05f;
            float f = Mathf.Lerp(170f, 105f, Mathf.Clamp01(t / 0.28f));
            float env = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((0.32f - t) / 0.18f);
            return Soft((Mathf.Sin(2f * Mathf.PI * f * t) * 0.48f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.10f + lpHu * 0.8f) * env);
        });
        _dodge = MakeClip("dodge", 0.26f, (t, _) =>
        {
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.26f)), 1.4f);
            float s = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(340f, 170f, Mathf.Clamp01(t / 0.26f)) * t) * 0.36f;
            return Soft(s * env);
        });
        _jump = MakeClip("jump", 0.22f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.012f) * Mathf.Clamp01((0.22f - t) / 0.14f);
            return Soft(Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 300f, Mathf.Clamp01(t / 0.22f)) * t) * 0.40f * env);
        });
        var rngLand = new System.Random(212); float lpL = 0f;
        _land = MakeClip("land", 0.32f, (t, _) =>
        {
            float n = Rnd(rngLand); lpL += (n - lpL) * 0.035f;
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 16f);
            return Soft((Mode(t, 62f, 18f) * 0.85f + Mode(t, 110f, 28f) * 0.25f + lpL * 1.0f) * env);
        });

        // --- Волки / лук / робот / монеты / огонь ---
        var rngHowl = new System.Random(301); float lpH = 0f;
        _howl = MakeClip("howl", 1.7f, (t, _) =>
        {
            float n = Rnd(rngHowl); lpH += (n - lpH) * 0.03f;
            float glide = Mathf.Lerp(480f, 300f, Mathf.Clamp01(t / 1.5f)) + Mathf.Sin(2f * Mathf.PI * 5.2f * t) * 14f;
            float env = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((1.7f - t) / 0.45f);
            float tone = Mathf.Sin(2f * Mathf.PI * glide * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * glide * 2f * t + 0.4f) * 0.16f;
            return Soft((tone + lpH * 0.6f) * env);
        });
        var rngYelp = new System.Random(302); float lpY = 0f;
        _wolfYelp = MakeClip("wolf_yelp", 0.38f, (t, _) =>
        {
            float n = Rnd(rngYelp); lpY += (n - lpY) * 0.04f;
            float f = t < 0.09f ? Mathf.Lerp(680f, 1420f, t / 0.09f) : Mathf.Lerp(1420f, 590f, (t - 0.09f) / 0.26f);
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((0.38f - t) / 0.18f);
            float tone = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.12f;
            return Soft((tone + lpY * 0.4f) * env);
        });
        var rngGrowl = new System.Random(303); float lpGr = 0f;
        _wolfGrowl = MakeClip("wolf_growl", 0.55f, (t, _) =>
        {
            float n = Rnd(rngGrowl); lpGr += (n - lpGr) * 0.035f;
            float f = Mathf.Lerp(98f, 62f, t / 0.55f);
            float trem = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 26f * t);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f));
            float tone = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.14f;
            return Soft((tone + lpGr * 1.0f) * trem * env);
        });
        var rngBow = new System.Random(304); float lpBow = 0f;
        _bowShot = MakeClip("bow_shot", 0.36f, (t, _) =>
        {
            float n = Rnd(rngBow); lpBow += (n - lpBow) * 0.05f;
            float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 12f);
            float twang = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 150f, t / 0.36f) * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * 380f * t) * 0.20f + Mathf.Sin(2f * Mathf.PI * 710f * t) * 0.08f;
            float whoosh = lpBow * Mathf.Exp(-t * 24f) * 0.9f;
            return Soft((twang + whoosh) * env);
        });
        var rngZap = new System.Random(305); float lpZ = 0f;
        _robotZap = MakeClip("robot_zap", 0.38f, (t, _) =>
        {
            float n = Rnd(rngZap); lpZ += (n - lpZ) * 0.06f;
            float env = Mathf.Clamp01(t / 0.012f) * Mathf.Clamp01((0.38f - t) / 0.16f);
            float buzz = Soft(Mathf.Sin(2f * Mathf.PI * 62f * t) * 1.8f) * (0.22f + 0.06f * Mathf.Sin(2f * Mathf.PI * 310f * t));
            float zap = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(900f, 300f, Mathf.Clamp01(t / 0.38f)) * t) * 0.22f;
            return Soft((buzz + zap + lpZ * 0.25f) * env);
        });
        _coin = MakeClip("coin", 0.30f, (t, _) =>
        {
            float s = Mode(t, 1568f, 12f) * 0.46f + Mode(t, 2093f, 14f) * 0.28f + Mode(t, 2637f, 18f) * 0.12f;
            float t2 = Mathf.Max(0f, t - 0.085f);
            float s2 = t2 > 0f ? (Mode(t2, 1760f, 14f) * 0.34f + Mode(t2, 2349f, 18f) * 0.16f) : 0f;
            return Soft((s + s2) * (1f - 0.2f * Mathf.Clamp01(t / 0.30f)));
        });
        var rngFire = new System.Random(307); float lpFir = 0f, lpFir2 = 0f;
        _fire = MakeClip("fire_crackle", 1.2f, (t, _) =>
        {
            float n = Rnd(rngFire); lpFir += (n - lpFir) * 0.025f; lpFir2 += (n - lpFir2) * 0.07f;
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1.2f - t) / 0.15f);
            float roar = lpFir * 1.6f + Mathf.Sin(2f * Mathf.PI * 44f * t) * 0.06f;
            return Soft((roar + lpFir2 * 0.22f) * env);
        });

        // --- M41: еда/лечение/крафт/подбор/UI/левелап/гром ---
        var rngEat = new System.Random(401); float lpE = 0f;
        _eat = MakeClip("eat", 0.42f, (t, _) =>
        {
            float n = Rnd(rngEat); lpE += (n - lpE) * 0.055f;
            float crunch = (t < 0.16f || (t > 0.22f && t < 0.36f))
                ? lpE * Mathf.Exp(-Mathf.Repeat(t, 0.22f) * 16f)
                : 0f;
            return Soft(crunch * 1.4f);
        });
        var rngHeal = new System.Random(402); float lpHl = 0f;
        _heal = MakeClip("heal", 0.55f, (t, _) =>
        {
            float n = Rnd(rngHeal); lpHl += (n - lpHl) * 0.03f;
            float rustle = lpHl * 0.9f * Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((0.55f - t) / 0.2f);
            float chime = (Mode(t, 660f, 7f) * 0.24f + Mode(t, 990f, 9f) * 0.14f) * Mathf.Clamp01((t - 0.18f) / 0.08f);
            return Soft(rustle + chime);
        });
        var rngCraft = new System.Random(403); float lpC = 0f;
        _craft = MakeClip("craft", 0.62f, (t, _) =>
        {
            float n = Rnd(rngCraft); lpC += (n - lpC) * 0.12f;
            float hit1 = (Mode(t, 700f, 15f) * 0.48f + Mode(t, 1180f, 26f) * 0.16f + lpC * 0.35f * Mathf.Exp(-t * 80f)) * Mathf.Clamp01(t / 0.005f);
            float tt = Mathf.Max(0f, t - 0.24f);
            float hit2 = tt > 0f ? (Mode(tt, 760f, 17f) * 0.42f + Mode(tt, 1280f, 28f) * 0.14f + lpC * 0.22f * Mathf.Exp(-tt * 40f)) : 0f;
            return Soft((hit1 * Mathf.Exp(-t * 14f) + hit2) * 0.9f);
        });
        _pickup = MakeClip("pickup", 0.18f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Exp(-t * 20f);
            return Soft(Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(540f, 860f, Mathf.Clamp01(t / 0.12f)) * t) * 0.45f * env);
        });
        _uiOpen = MakeClip("ui_open", 0.14f, (t, _) =>
            Soft((Mode(t, 520f, 26f) * 0.5f + Mode(t, 780f, 34f) * 0.18f) * Mathf.Clamp01(t / 0.006f)));
        _uiClose = MakeClip("ui_close", 0.13f, (t, _) =>
            Soft((Mode(t, 420f, 28f) * 0.5f + Mode(t, 610f, 36f) * 0.16f) * Mathf.Clamp01(t / 0.006f)));
        _levelUp = MakeClip("level_up", 0.95f, (t, _) =>
        {
            float s = 0f;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < notes.Length; k++)
            {
                float tt = t - k * 0.11f;
                if (tt > 0f) s += (Mathf.Sin(2f * Mathf.PI * notes[k] * tt) * 0.30f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * tt) * 0.05f) * Mathf.Exp(-tt * 3.8f) * Mathf.Clamp01(tt / 0.015f);
            }
            return Soft(s);
        });
        _questDone = MakeClip("quest_done", 0.55f, (t, _) =>
        {
            float s = Mode(t, 659.25f, 7f) * 0.35f + Mode(t, 880f, 8f) * 0.20f;
            float tt = Mathf.Max(0f, t - 0.16f);
            if (tt > 0f) s += Mode(tt, 783.99f, 7f) * 0.26f + Mode(tt, 1046.5f, 8f) * 0.16f;
            return Soft(s);
        });
        var rngTh = new System.Random(409); float lpThun = 0f, lpTh2 = 0f;
        _thunder = MakeClip("thunder", 2.6f, (t, _) =>
        {
            float n = Rnd(rngTh); lpThun += (n - lpThun) * 0.008f; lpTh2 += (lpThun - lpTh2) * 0.02f;
            float env = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((2.6f - t) / 0.9f);
            float rumble = lpTh2 * 7.0f + Mathf.Sin(2f * Mathf.PI * 44f * t) * 0.14f * Mathf.Exp(-t * 1.8f);
            return Soft(rumble * env);
        });

        Settings.Load();
        AudioListener.volume = Settings.MasterVolume;
    }

    private delegate float Sample(float t, int i);

    private static AudioClip MakeClip(string name, float seconds, Sample gen)
    {
        int len = Mathf.CeilToInt(seconds * Rate);
        var data = new float[len];
        float peak = 0.0001f;
        float lp = 0f, hp = 0f, prev = 0f;
        for (int i = 0; i < len; i++)
        {
            float x = Soft(gen(i / (float)Rate, i));
            // M44/M45: мягкий срез верха (~7 кГц) и снятие постоянной составляющей
            lp += (x - lp) * 0.65f;
            hp = lp - prev + 0.995f * hp;
            prev = lp;
            data[i] = hp;
            float a = Mathf.Abs(hp);
            if (a > peak) peak = a;
        }
        // M45: запас по громкости (0.62 вместо 0.88) — микс не упирается в 0 dBFS
        float norm = 0.62f / peak;
        int fadeIn = Mathf.Min(len / 8, Rate / 200);
        int fadeOut = Mathf.Min(len / 4, Rate / 40);
        for (int i = 0; i < len; i++)
        {
            float v = data[i] * norm;
            if (i < fadeIn) v *= i / (float)fadeIn;
            if (i > len - fadeOut - 1) v *= (len - 1 - i) / (float)fadeOut;
            data[i] = Mathf.Clamp(v, -1f, 1f);
        }
        var clip = AudioClip.Create(name, len, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // ----- M45: пул голосов -----

    private static void EnsurePool()
    {
        if (_pool != null) return;
        var root = new GameObject("GameAudioPool");
        Object.DontDestroyOnLoad(root);
        _poolRoot = root.transform;
        _pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var go = new GameObject("voice" + i);
            go.transform.SetParent(_poolRoot, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0f;
            _pool[i] = s;
        }
    }

    private static AudioSource AcquireVoice()
    {
        EnsurePool();
        for (int k = 0; k < PoolSize; k++)
        {
            int idx = (_poolNext + k) % PoolSize;
            if (!_pool[idx].isPlaying)
            {
                _poolNext = (idx + 1) % PoolSize;
                return _pool[idx];
            }
        }
        int steal = _poolNext;
        _poolNext = (_poolNext + 1) % PoolSize;
        _pool[steal].Stop();
        return _pool[steal];
    }

    private static void Register(string clipName)
    {
        PlayedCount++;
        int count;
        _counts.TryGetValue(clipName, out count);
        _counts[clipName] = count + 1;
        LastClipName = clipName;
    }

    /// <summary>M29/M41: сброс телеметрии (для самопроверок звука).</summary>
    public static void ResetTelemetry()
    {
        PlayedCount = 0;
        LastClipName = "";
        _counts.Clear();
    }

    public static int CountOf(string clipName)
    {
        int v;
        _counts.TryGetValue(clipName ?? "", out v);
        return v;
    }

    /// <summary>3D-звук в точке мира с позиционным затуханием (до 70 м).</summary>
    public static void PlayAt(Vector3 pos, AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;
        Register(clip.name);

        var cam = Camera.main;
        if (cam == null) return;
        float d = Vector3.Distance(pos, cam.transform.position);
        if (d > 70f) return;

        var src = AcquireVoice();
        src.transform.position = pos;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 3f;
        src.maxDistance = 70f;
        src.spread = 15f;
        src.loop = false;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.Play();
    }

    /// <summary>M41: 2D-звук (UI, левелап, гром) — без пространственного затухания.</summary>
    public static void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;
        Register(clip.name);

        var cam = Camera.main;
        var src = AcquireVoice();
        if (cam != null) src.transform.position = cam.transform.position;
        src.spatialBlend = 0f;
        src.loop = false;
        src.clip = clip;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.Play();
    }

    /// <summary>M41: шаг по поверхности (трава/песок/камень/вода) с лёгкой вариацией высоты.</summary>
    public static void Footstep(Vector3 pos, string surface, float volume = 0.42f)
    {
        EnsureInit();
        AudioClip clip = _step;
        string s = surface ?? "";
        if (s == "water") clip = _stepWater;
        else if (s == "stone" || s == "wood") clip = s == "stone" ? _stepStone : _stepWood;
        else if (s == "sand") clip = _stepSand;
        else if (s == "grass") clip = _stepGrass;
        _stepCounter++;
        float pitch = 0.94f + ((_stepCounter * 37) % 9) * 0.015f;
        PlayAt(pos, clip, volume, pitch);
    }

    public static string SurfaceAt(Vector3 pos)
    {
        if (PlayerController.WaterDepth > 0.3f) return "water";
        var w = WorldGenerator.Instance;
        if (w == null) return "grass";
        Biome b = BiomeMap.At(pos.x, pos.z);
        switch (b)
        {
            case Biome.Desert:
            case Biome.Salt: return "sand";
            case Biome.Rocks:
            case Biome.Ruins:
            case Biome.Ash:
            case Biome.Canyon: return "stone";
            default: return "grass";
        }
    }

    public static AudioClip Step => _step;
    public static AudioClip StepGrass => _stepGrass;
    public static AudioClip StepSand => _stepSand;
    public static AudioClip StepStone => _stepStone;
    public static AudioClip StepWater => _stepWater;
    public static AudioClip StepWood => _stepWood;
    public static AudioClip Hit => _hit;
    public static AudioClip Thud => _thud;
    public static AudioClip Howl => _howl;
    public static AudioClip Swing => _swing;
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
    // M41: новые клипы
    public static AudioClip Block => _block;
    public static AudioClip Hurt => _hurt;
    public static AudioClip Dodge => _dodge;
    public static AudioClip Jump => _jump;
    public static AudioClip Land => _land;
    public static AudioClip Eat => _eat;
    public static AudioClip Heal => _heal;
    public static AudioClip Craft => _craft;
    public static AudioClip Pickup => _pickup;
    public static AudioClip UiOpen => _uiOpen;
    public static AudioClip UiClose => _uiClose;
    public static AudioClip LevelUp => _levelUp;
    public static AudioClip QuestDone => _questDone;
    public static AudioClip Thunder => _thunder;
}
