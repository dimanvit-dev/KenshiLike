using UnityEngine;

/// <summary>
/// M24: Скрытность героя (Agent A). Удержание Ctrl — герой крадётся: идёт медленно и присев;
/// враги замечают его только вблизи (спереди ~6 м, со спины ~3,6 м вместо 14 у бандитов,
/// 16–24 у волков, 18–24 у роботов). Удар в спину из скрытности наносит усиленный урон.
/// Состояние обновляет PlayerController каждый кадр; ИИ (Bandit, Wolf, Robot) только читает.
/// </summary>
public static class Stealth
{
    /// <summary>Множитель урона за удар в спину из скрытности.</summary>
    public const float BackstabMultiplier = 2.2f;

    /// <summary>Множитель скорости, пока герой крадётся.</summary>
    public const float SneakSpeedMultiplier = 0.5f;

    // Дальность обнаружения в скрытности — доля от обычной: спереди больше, со спины меньше
    private const float FrontDetectMul = 0.42f;
    private const float BackDetectMul = 0.26f;
    private const float MinDetectRange = 2.8f;

    /// <summary>Герой крадётся прямо сейчас (Ctrl удерживается).</summary>
    public static bool IsSneaking { get; private set; }

    /// <summary>Плавный переход позы 0..1 (для анимации приседа).</summary>
    public static float Visual { get; private set; }

    /// <summary>Сколько раз герой вошёл в скрытность (счётчик для проверок).</summary>
    public static int SneaksStarted { get; private set; }

    /// <summary>Сколько было ударов в спину из скрытности (счётчик для проверок).</summary>
    public static int Backstabs { get; private set; }

    /// <summary>Множитель скорости героя от скрытности.</summary>
    public static float SpeedMultiplier => IsSneaking ? SneakSpeedMultiplier : 1f;

    /// <summary>Текст-индикатор для HUD, пока герой крадётся.</summary>
    public static string HudText =>
        Visual > 0.35f ? "СКРЫТНОСТЬ: вас заметят вблизи, удар в спину ×2.2" : "";

    private static Vector3 _playerPos;
    private static bool _hasPlayerPos;

    /// <summary>Установить состояние скрытности (вызывает PlayerController каждый кадр).</summary>
    public static void SetSneaking(bool sneaking, Vector3 playerPosition)
    {
        _playerPos = playerPosition;
        _hasPlayerPos = true;

        if (sneaking == IsSneaking) return;

        IsSneaking = sneaking;
        if (sneaking)
        {
            SneaksStarted++;
            Debug.Log("[Sneak] герой крадётся: обнаружение спереди ~6 м, со спины ~3,6 м");
        }
        else
        {
            Debug.Log("[Sneak] герой выпрямился");
        }
    }

    /// <summary>Сгладить позу к текущему состоянию (вызывает PlayerController каждый кадр).</summary>
    public static void Tick(float deltaTime)
    {
        Visual = Mathf.MoveTowards(Visual, IsSneaking ? 1f : 0f, deltaTime * 5f);
    }

    /// <summary>Сброс состояния (новая игра/самопроверка).</summary>
    public static void Reset()
    {
        IsSneaking = false;
        Visual = 0f;
    }

    /// <summary>
    /// Дальность обнаружения героя наблюдателем: без скрытности — baseRange,
    /// в скрытности — доля от неё (герой перед наблюдателем — больше, со спины — меньше),
    /// но не меньше MinDetectRange.
    /// </summary>
    public static float DetectRange(float baseRange, Transform observer)
    {
        if (!IsSneaking || !_hasPlayerPos || observer == null) return baseRange * Weather.DetectMultiplier; // T-051: погода

        Vector3 toHero = _playerPos - observer.position;
        toHero.y = 0f;
        float mul = BackDetectMul;
        if (toHero.sqrMagnitude > 0.0001f)
        {
            float facing = Vector3.Dot(observer.forward, toHero.normalized);
            mul = facing > 0.15f ? FrontDetectMul : BackDetectMul;
        }
        return Mathf.Max(MinDetectRange, baseRange * mul * Weather.DetectMultiplier);
    }

    /// <summary>Бьёт ли герой в спину: он крадётся, а цель смотрит в другую сторону (не на него).</summary>
    public static bool IsBackstab(Transform attacker, Transform target)
    {
        if (!IsSneaking || attacker == null || target == null) return false;
        Vector3 toAttacker = attacker.position - target.position;
        toAttacker.y = 0f;
        if (toAttacker.sqrMagnitude < 0.0001f) return false;
        return Vector3.Dot(target.forward, toAttacker.normalized) < 0.2f;
    }

    /// <summary>Учесть удар в спину: вернуть усиленный урон, записать счётчик и лог.</summary>
    public static float RegisterBackstab(float damage, Transform target)
    {
        Backstabs++;
        float dealt = damage * BackstabMultiplier;
        Debug.Log($"[Sneak] удар в спину ({target.name}): {damage:0} -> {dealt:0}");
        return dealt;
    }
}
