using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный звук без внешних ассетов. M41: более плотный синтез (несколько
/// негармонических мод, отфильтрованный детерминированный шум, атака/затухание,
/// нормализация и фейды от щелчков), шаги по поверхности, UI/бой/лечение/крафт,
/// 2D-звуки для интерфейса и 3D-PlayAt для мира. Имена старых клипов сохранены
/// для телеметрии самопроверок (-enemysfx, -worldsfxtest).
/// </summary>
public static class GameAudio
{
    private const int Rate = 44100;

    private static AudioClip _step, _hit, _howl, _thud, _swing;
    private static AudioClip _swingHeavy, _fleshHit, _parry, _death, _wolfYelp, _wolfGrowl, _bowShot, _robotZap, _coin, _fire;
    private static AudioClip _stepGrass, _stepSand, _stepStone, _stepWater, _stepWood;
    private static AudioClip _block, _hurt, _dodge, _jump, _land, _eat, _heal, _craft, _pickup, _uiOpen, _uiClose, _levelUp, _questDone, _thunder;
    private static bool _init;
    private static int _stepCounter;
    private static readonly System.Random SurfaceRng = new System.Random(4117);

    private static readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
    public static int PlayedCount { get; private set; }
    public static string LastClipName { get; private set; } = "";

    private static float Rnd(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);
    private static float Mode(float t, float freq, float decay) => Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * decay);
    private static float Satur(float v) => Mathf.Clamp(v, -1f, 1f);
    private static float Soft(float v) => v / (1f + Mathf.Abs(v) * 0.6f);

    public static void EnsureInit()
    {
        if (_init) return;
        _init = true;

        // --- Шаги: базовый и по поверхностям ---
        var rngStep = new System.Random(101);
        float lp = 0f;
        _step = MakeClip("step", 0.18f, (t, _) =>
        {
            float n = Rnd(rngStep);
            lp += (n - lp) * 0.22f;
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 26f);
            return (Mode(t, 74f, 30f) * 0.7f + lp * 0.35f + n * Mathf.Exp(-t * 90f) * 0.16f) * env;
        });
        var rngG = new System.Random(102); float lpG = 0f;
        _stepGrass = MakeClip("step_grass", 0.20f, (t, _) =>
        {
            float n = Rnd(rngG); lpG += (n - lpG) * 0.10f;
            float env = Mathf.Clamp01(t / 0.02f) * Mathf.Exp(-t * 18f);
            return (lpG * 0.8f + n * Mathf.Exp(-t * 55f) * 0.18f + Mode(t, 68f, 34f) * 0.35f) * env;
        });
        var rngS = new System.Random(103); float lpS = 0f;
        _stepSand = MakeClip("step_sand", 0.22f, (t, _) =>
        {
            float n = Rnd(rngS); lpS += (n - lpS) * 0.30f;
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Exp(-t * 16f);
            return (lpS * 0.55f + n * 0.22f * Mathf.Exp(-t * 35f) + Mode(t, 80f, 36f) * 0.22f) * env;
        });
        var rngSt = new System.Random(104); float lpSt = 0f;
        _stepStone = MakeClip("step_stone", 0.20f, (t, _) =>
        {
            float n = Rnd(rngSt); lpSt += (n - lpSt) * 0.35f;
            float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 28f);
            return (Mode(t, 118f, 40f) * 0.55f + Mode(t, 690f, 75f) * 0.28f + lpSt * 0.4f + n * Mathf.Exp(-t * 120f) * 0.22f) * env;
        });
        var rngW = new System.Random(105); float lpW = 0f;
        _stepWater = MakeClip("step_water", 0.42f, (t, _) =>
        {
            float n = Rnd(rngW); lpW += (n - lpW) * 0.16f;
            float env = Mathf.Clamp01(t / 0.025f) * Mathf.Exp(-t * 9f);
            float splash = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 180f, Mathf.Clamp01(t / 0.35f)) * t) * 0.12f * Mathf.Exp(-t * 12f);
            return (lpW * 0.85f + n * 0.25f * Mathf.Exp(-t * 22f) + splash) * env;
        });
        var rngWd = new System.Random(106);
        _stepWood = MakeClip("step_wood", 0.24f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 24f);
            return (Mode(t, 168f, 34f) * 0.7f + Mode(t, 312f, 46f) * 0.35f + Mode(t, 505f, 60f) * 0.15f + Rnd(rngWd) * Mathf.Exp(-t * 110f) * 0.15f) * env;
        });

        // --- Бой ---
        var rngHit = new System.Random(201); float lpHit = 0f;
        _hit = MakeClip("hit", 0.46f, (t, _) =>
        {
            float n = Rnd(rngHit); lpHit += (n - lpHit) * 0.25f;
            float body = Mode(t, 210f, 26f) * 0.55f + Mode(t, 1130f, 17f) * 0.36f + Mode(t, 1840f, 22f) * 0.24f
                       + Mode(t, 2760f, 30f) * 0.16f + Mode(t, 3980f, 42f) * 0.10f;
            float click = n * Mathf.Exp(-t * 180f) * 0.75f;
            float ring = (Mode(t, 640f, 12f) * 0.16f + Mode(t, 1590f, 15f) * 0.12f) * Mathf.Clamp01(1f - t / 0.46f);
            return Soft((body + click + ring + lpHit * 0.25f) * (1f - 0.35f * Mathf.Clamp01(t / 0.46f)));
        });
        var rngThud = new System.Random(202); float lpTh = 0f;
        _thud = MakeClip("thud", 0.60f, (t, _) =>
        {
            float n = Rnd(rngThud); lpTh += (n - lpTh) * 0.08f;
            float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * 11f);
            return (Mode(t, 48f, 12f) * 0.9f + Mode(t, 84f, 18f) * 0.45f + lpTh * 0.75f + n * Mathf.Exp(-t * 25f) * 0.22f) * env;
        });
        var rngSw = new System.Random(203); float lpSw = 0f;
        _swing = MakeClip("swing", 0.30f, (t, _) =>
        {
            float n = Rnd(rngSw); lpSw += (n - lpSw) * Mathf.Lerp(0.35f, 0.08f, Mathf.Clamp01(t / 0.30f));
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.30f)), 1.6f);
            float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(780f, 360f, t / 0.30f) * t) * 0.14f;
            return (lpSw * 0.85f + n * 0.18f + tone) * env;
        });
        var rngSH = new System.Random(204); float lpSH = 0f;
        _swingHeavy = MakeClip("swing_heavy", 0.46f, (t, _) =>
        {
            float n = Rnd(rngSH); lpSH += (n - lpSH) * 0.10f;
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.46f)), 1.3f);
            float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 120f, t / 0.46f) * t) * 0.28f;
            return (lpSH * 0.9f + n * 0.20f + tone + Mode(t, 72f, 14f) * 0.25f) * env;
        });
        var rngFlesh = new System.Random(205); float lpF = 0f;
        _fleshHit = MakeClip("flesh_hit", 0.28f, (t, _) =>
        {
            float n = Rnd(rngFlesh); lpF += (n - lpF) * 0.12f;
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 22f);
            return (Mode(t, 72f, 26f) * 0.7f + Mode(t, 150f, 38f) * 0.4f + lpF * 0.85f + n * Mathf.Exp(-t * 80f) * 0.2f) * env;
        });
        var rngBlock = new System.Random(206); float lpBl = 0f;
        _block = MakeClip("block", 0.28f, (t, _) =>
        {
            float n = Rnd(rngBlock); lpBl += (n - lpBl) * 0.4f;
            float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 22f);
            return (Mode(t, 310f, 34f) * 0.55f + Mode(t, 880f, 50f) * 0.22f + lpBl * 0.3f + n * Mathf.Exp(-t * 160f) * 0.28f) * env;
        });
        var rngParry = new System.Random(207);
        _parry = MakeClip("parry", 0.85f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 5.5f);
            float ring = Mode(t, 1380f, 6f) * 0.42f + Mode(t, 2110f, 7.5f) * 0.32f + Mode(t, 3260f, 10f) * 0.22f
                       + Mode(t, 4480f, 13f) * 0.15f + Mode(t, 5620f, 16f) * 0.09f + Mode(t, 6900f, 22f) * 0.06f;
            float shimmer = Mathf.Sin(2f * Mathf.PI * 7.5f * t) * 0.08f * Mathf.Exp(-t * 5f);
            float transient = Rnd(rngParry) * Mathf.Exp(-t * 140f) * 0.75f;
            return Soft((ring * (0.85f + shimmer) + transient) * env);
        });
        var rngDeath = new System.Random(208); float lpD = 0f;
        _death = MakeClip("death", 0.72f, (t, _) =>
        {
            float n = Rnd(rngDeath); lpD += (n - lpD) * 0.15f;
            float f = Mathf.Lerp(235f, 78f, Mathf.Clamp01(t / 0.62f));
            float rough = 1f + 0.4f * Mathf.Sin(2f * Mathf.PI * 34f * t);
            float env = Mathf.Clamp01(t / 0.025f) * Mathf.Clamp01((0.72f - t) / 0.30f);
            float voice = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.18f) * rough;
            return Soft((voice + lpD * 0.6f * Mathf.Exp(-t * 5f)) * env);
        });
        var rngHurt = new System.Random(209); float lpHu = 0f;
        _hurt = MakeClip("hurt", 0.32f, (t, _) =>
        {
            float n = Rnd(rngHurt); lpHu += (n - lpHu) * 0.2f;
            float f = Mathf.Lerp(170f, 105f, Mathf.Clamp01(t / 0.28f));
            float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((0.32f - t) / 0.18f);
            return Soft((Mathf.Sin(2f * Mathf.PI * f * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * f * 2.1f * t) * 0.16f + lpHu * 0.55f) * env);
        });
        var rngDodge = new System.Random(210);
        _dodge = MakeClip("dodge", 0.26f, (t, _) =>
        {
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.26f)), 1.4f);
            float n = Rnd(rngDodge);
            return (n * 0.25f + Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 240f, t / 0.26f) * t) * 0.18f) * env;
        });
        var rngJump = new System.Random(211);
        _jump = MakeClip("jump", 0.22f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.22f - t) / 0.14f);
            return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 320f, t / 0.22f) * t) * 0.35f + Rnd(rngJump) * 0.15f) * env;
        });
        var rngLand = new System.Random(212); float lpL = 0f;
        _land = MakeClip("land", 0.32f, (t, _) =>
        {
            float n = Rnd(rngLand); lpL += (n - lpL) * 0.12f;
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 17f);
            return (Mode(t, 62f, 20f) * 0.8f + lpL * 0.6f + n * Mathf.Exp(-t * 45f) * 0.18f) * env;
        });

        // --- Волки / лук / робот / монеты / огонь ---
        var rngHowl = new System.Random(301); float lpH = 0f;
        _howl = MakeClip("howl", 1.7f, (t, _) =>
        {
            float n = Rnd(rngHowl); lpH += (n - lpH) * 0.12f;
            float glide = Mathf.Lerp(480f, 300f, Mathf.Clamp01(t / 1.5f)) + Mathf.Sin(2f * Mathf.PI * 5.2f * t) * 14f;
            float env = Mathf.Clamp01(t / 0.18f) * Mathf.Clamp01((1.7f - t) / 0.45f);
            float tone = Mathf.Sin(2f * Mathf.PI * glide * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * glide * 2f * t + 0.4f) * 0.22f
                       + Mathf.Sin(2f * Mathf.PI * glide * 3f * t) * 0.08f;
            return Soft((tone + lpH * 0.25f) * env);
        });
        var rngYelp = new System.Random(302);
        _wolfYelp = MakeClip("wolf_yelp", 0.38f, (t, _) =>
        {
            float f = t < 0.09f ? Mathf.Lerp(680f, 1420f, t / 0.09f) : Mathf.Lerp(1420f, 590f, (t - 0.09f) / 0.26f);
            float env = Mathf.Clamp01(t / 0.012f) * Mathf.Clamp01((0.38f - t) / 0.18f);
            float tone = Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.18f;
            return Soft((tone + Rnd(rngYelp) * 0.12f) * env);
        });
        var rngGrowl = new System.Random(303); float lpGr = 0f;
        _wolfGrowl = MakeClip("wolf_growl", 0.55f, (t, _) =>
        {
            float n = Rnd(rngGrowl); lpGr += (n - lpGr) * 0.10f;
            float f = Mathf.Lerp(98f, 62f, t / 0.55f);
            float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 26f * t);
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.55f));
            float tone = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.18f;
            return Soft((tone + lpGr * 0.7f) * trem * env);
        });
        var rngBow = new System.Random(304);
        _bowShot = MakeClip("bow_shot", 0.36f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 13f);
            float twang = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 150f, t / 0.36f) * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * 380f * t) * 0.22f + Mathf.Sin(2f * Mathf.PI * 710f * t) * 0.10f;
            float whoosh = Rnd(rngBow) * Mathf.Exp(-t * 28f) * 0.35f;
            return Soft((twang + whoosh) * env);
        });
        var rngZap = new System.Random(305);
        _robotZap = MakeClip("robot_zap", 0.38f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.008f) * Mathf.Clamp01((0.38f - t) / 0.16f);
            float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 62f * t)) * (Mathf.Sin(2f * Mathf.PI * 310f * t) * 0.25f);
            float zap = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2400f, 420f, t / 0.38f) * t) * 0.22f;
            float crackle = Rnd(rngZap) * 0.22f;
            return Soft((buzz + zap + crackle) * env);
        });
        var rngCoin = new System.Random(306);
        _coin = MakeClip("coin", 0.30f, (t, _) =>
        {
            float s = Mode(t, 2360f, 12f) * 0.5f + Mode(t, 3180f, 14f) * 0.32f + Mode(t, 4120f, 17f) * 0.18f;
            float t2 = Mathf.Max(0f, t - 0.085f);
            float s2 = t2 > 0f ? (Mode(t2, 2710f, 14f) * 0.4f + Mode(t2, 3640f, 17f) * 0.25f) : 0f;
            return Soft((s + s2) * (1f - 0.2f * Mathf.Clamp01(t / 0.30f)));
        });
        var rngFire = new System.Random(307); float lpFir = 0f;
        _fire = MakeClip("fire_crackle", 1.2f, (t, _) =>
        {
            float n = Rnd(rngFire); lpFir += (n - lpFir) * 0.07f;
            float pop = rngFire.NextDouble() < 0.008 ? Rnd(rngFire) * 1.1f : 0f;
            float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((1.2f - t) / 0.12f);
            float roar = lpFir * 0.55f + Mathf.Sin(2f * Mathf.PI * 41f * t) * 0.08f;
            return Soft((roar + pop * 0.7f + n * 0.06f) * env);
        });

        // --- M41: еда/лечение/крафт/подбор/UI/левелап/гром ---
        var rngEat = new System.Random(401); float lpE = 0f;
        _eat = MakeClip("eat", 0.42f, (t, _) =>
        {
            float n = Rnd(rngEat); lpE += (n - lpE) * 0.25f;
            float crunch = (t < 0.16f || (t > 0.22f && t < 0.36f)) ? (lpE * 0.7f + n * 0.35f) * Mathf.Exp(-Mathf.Repeat(t, 0.22f) * 18f) : 0f;
            return Soft(crunch);
        });
        var rngHeal = new System.Random(402); float lpHl = 0f;
        _heal = MakeClip("heal", 0.55f, (t, _) =>
        {
            float n = Rnd(rngHeal); lpHl += (n - lpHl) * 0.08f;
            float rustle = lpHl * 0.6f * Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((0.55f - t) / 0.2f);
            float chime = (Mode(t, 660f, 7f) * 0.22f + Mode(t, 990f, 9f) * 0.16f) * Mathf.Clamp01((t - 0.18f) / 0.08f);
            return Soft(rustle + chime);
        });
        var rngCraft = new System.Random(403); float lpC = 0f;
        _craft = MakeClip("craft", 0.62f, (t, _) =>
        {
            float n = Rnd(rngCraft); lpC += (n - lpC) * 0.35f;
            float hit1 = (Mode(t, 760f, 16f) * 0.45f + Mode(t, 1880f, 24f) * 0.25f + n * Mathf.Exp(-t * 120f) * 0.35f) * Mathf.Clamp01(t / 0.002f);
            float tt = Mathf.Max(0f, t - 0.24f);
            float hit2 = tt > 0f ? (Mode(tt, 820f, 18f) * 0.4f + Mode(tt, 2050f, 26f) * 0.22f + lpC * 0.25f * Mathf.Exp(-tt * 40f)) : 0f;
            return Soft((hit1 * Mathf.Exp(-t * 14f) + hit2) * 0.9f);
        });
        var rngPick = new System.Random(404);
        _pickup = MakeClip("pickup", 0.18f, (t, _) =>
        {
            float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 20f);
            return (Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(540f, 880f, Mathf.Clamp01(t / 0.12f)) * t) * 0.45f + Rnd(rngPick) * 0.06f) * env;
        });
        var rngU1 = new System.Random(405);
        _uiOpen = MakeClip("ui_open", 0.14f, (t, _) => (Mode(t, 520f, 26f) * 0.5f + Mode(t, 780f, 34f) * 0.22f + Rnd(rngU1) * Mathf.Exp(-t * 150f) * 0.12f) * Mathf.Clamp01(t / 0.002f));
        var rngU2 = new System.Random(406);
        _uiClose = MakeClip("ui_close", 0.13f, (t, _) => (Mode(t, 420f, 28f) * 0.5f + Mode(t, 610f, 36f) * 0.2f + Rnd(rngU2) * Mathf.Exp(-t * 150f) * 0.10f) * Mathf.Clamp01(t / 0.002f));
        var rngLvl = new System.Random(407);
        _levelUp = MakeClip("level_up", 0.95f, (t, _) =>
        {
            float s = 0f;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < notes.Length; k++)
            {
                float tt = t - k * 0.11f;
                if (tt > 0f) s += (Mathf.Sin(2f * Mathf.PI * notes[k] * tt) * 0.30f + Mathf.Sin(2f * Mathf.PI * notes[k] * 2f * tt) * 0.08f) * Mathf.Exp(-tt * 3.8f) * Mathf.Clamp01(tt / 0.01f);
            }
            return Soft(s);
        });
        var rngQ = new System.Random(408);
        _questDone = MakeClip("quest_done", 0.55f, (t, _) =>
        {
            float s = Mode(t, 659.25f, 7f) * 0.35f + Mode(t, 880f, 8f) * 0.25f;
            float tt = Mathf.Max(0f, t - 0.16f);
            if (tt > 0f) s += Mode(tt, 783.99f, 7f) * 0.3f + Mode(tt, 1046.5f, 8f) * 0.2f;
            return Soft(s);
        });
        var rngTh = new System.Random(409); float lpThun = 0f, lpTh2 = 0f;
        _thunder = MakeClip("thunder", 2.6f, (t, _) =>
        {
            float n = Rnd(rngTh); lpThun += (n - lpThun) * 0.02f; lpTh2 += (lpThun - lpTh2) * 0.05f;
            float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((2.6f - t) / 0.9f);
            float rumble = lpTh2 * 3.2f + Mathf.Sin(2f * Mathf.PI * 34f * t) * 0.15f * Mathf.Exp(-t * 1.8f);
            float crack = (rngTh.NextDouble() < 0.002 ? Rnd(rngTh) * 0.8f : 0f) * Mathf.Clamp01(1f - t / 1.2f);
            return Soft((rumble + crack) * env);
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
        for (int i = 0; i < len; i++)
        {
            float v = Satur(gen(i / (float)Rate, i));
            data[i] = v;
            if (Mathf.Abs(v) > peak) peak = Mathf.Abs(v);
        }
        // Нормализация и короткие фейды — без щелчков и разной громкости клипов
        float norm = 0.88f / peak;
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

    /// <summary>3D-звук в точке мира с позиционным затуханием (до 90 м).</summary>
    public static void PlayAt(Vector3 pos, AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;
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
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2.5f;
        src.maxDistance = 90f;
        src.dopplerLevel = 0f;
        src.spread = 20f;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.PlayOneShot(clip);
        Object.Destroy(go, clip.length / Mathf.Max(0.5f, src.pitch) + 0.5f);
    }

    /// <summary>M41: 2D-звук (UI, левелап, гром) — без пространственного затухания.</summary>
    public static void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        EnsureInit();
        if (clip == null) return;
        PlayedCount++;
        int count;
        _counts.TryGetValue(clip.name, out count);
        _counts[clip.name] = count + 1;
        LastClipName = clip.name;

        var go = new GameObject("Sfx2D");
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
        src.PlayOneShot(clip);
        Object.Destroy(go, clip.length / Mathf.Max(0.5f, src.pitch) + 0.4f);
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
