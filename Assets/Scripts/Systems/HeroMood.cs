using UnityEngine;

/// <summary>
/// T-020: Настроение и срывы героя (RimWorld). Шкала настроения 0..100 зависит от:
/// ран (Wounds.AnyWound/тяжесть), голода (Hunger.Value), одиночества (Companion.AliveCount==0)
/// и побед (дельта GameProgress.BanditsKilled — победа поднимает настроение).
/// При низкой настроенности — срывы:
///  - Паника (Mood < 20): герой отказывается драться (удары блокируются 3 с);
///  - Ярость (Mood < 10): ×1.3 урон, но контроль потерян (герой не блокирует);
///  - Отчаяние (Mood < 5): скорость ×0.7.
/// Настроение slowly восстанавливается (+1/с до 50, если нет острых факторов) и падает от
/// ран/голода/одиночества. Победа (+5 BanditsKilled) даёт всплеск +15.
/// </summary>
public static class HeroMood
{
    private static float _mood = 70f; // стартовое настроение
    private static float _panicUntil;   // время конца паники (отказ драться)
    private static float _furyUntil;    // время конца ярости (×1.3 урон)
    private static float _despairUntil; // время конца отчаяния (×0.7 скорость)
    private static int _lastBanditsKilled;
    private static float _lastMoodDropT;

    /// <summary>Текущее настроение 0..100.</summary>
    public static float Mood => _mood;

    /// <summary>Паника: герой отказывается драться (удары блокируются).</summary>
    public static bool IsPanicking => Time.time < _panicUntil;
    /// <summary>Ярость: ×1.3 урон, но не блокирует.</summary>
    public static bool IsFurious => Time.time < _furyUntil;
    /// <summary>Отчаяние: скорость ×0.7.</summary>
    public static bool IsDespairing => Time.time < _despairUntil;

    /// <summary>Множитель урона от ярости (T-020).</summary>
    public static float DamageMultiplier => IsFurious ? 1.3f : 1f;
    /// <summary>Множитель скорости от отчаяния (T-020).</summary>
    public static float MoveMultiplier => IsDespairing ? 0.7f : 1f;
    /// <summary>Текст статуса для HUD.</summary>
    public static string StatusText
    {
        get
        {
            if (IsPanicking) return "ПАНИКА — герой отказывается драться!";
            if (IsFurious) return "ЯРОСТЬ — урон ×1.3, но герой не блокирует";
            if (IsDespairing) return "ОТЧАЯНИЕ — скорость ×0.7";
            return "";
        }
    }

    /// <summary>Вызывается каждый кадр из MonoBehaviour-драйвера (HeroMoodDriver) или из SwordCombat.Update.</summary>
    public static void Tick(float dt)
    {
        // Падение настроения от острых факторов
        float drop = 0f;
        if (Wounds.AnyWound) drop += 2f * dt; // раны давят
        if (Hunger.Hungry) drop += 3f * dt;   // голод
        if (Hunger.Starving) drop += 5f * dt; // истощение
        if (Companion.AliveCount == 0) drop += 1f * dt; // одиночество

        // Медленное восстановление к 50, если нет острых факторов
        float target = drop > 0f ? 0f : 50f;
        _mood = Mathf.MoveTowards(_mood, target, (drop > 0f ? drop : 1f) * dt);
        _mood = Mathf.Clamp(_mood, 0f, 100f);

        // Победа (дельта BanditsKilled) — всплеск настроения
        int killed = GameProgress.BanditsKilled;
        if (killed > _lastBanditsKilled)
        {
            int delta = killed - _lastBanditsKilled;
            _mood = Mathf.Clamp(_mood + 5f * delta, 0f, 100f); // +5 за убийство
            _lastBanditsKilled = killed;
            if (delta > 0) ControlsHint.Notice($"Победа: настроение +{5 * delta}");
        }

        // Срывы при низкой настроенности (раз в 5 с проверка, чтобы не спамить)
        if (Time.time - _lastMoodDropT >= 5f)
        {
            _lastMoodDropT = Time.time;
            if (_mood < 20f && !IsPanicking)
            {
                _panicUntil = Time.time + 3f;
                ControlsHint.Notice("ПАНИКА: герой в ужасе отказывается драться!");
                Debug.Log($"[HeroMood] паника: настроение {_mood:0}");
            }
            if (_mood < 10f && !IsFurious)
            {
                _furyUntil = Time.time + 5f;
                ControlsHint.Notice("ЯРОСТЬ: герой бьёт ×1.3, но не блокирует!");
                Debug.Log($"[HeroMood] ярость: настроение {_mood:0}");
            }
            if (_mood < 5f && !IsDespairing)
            {
                _despairUntil = Time.time + 8f;
                ControlsHint.Notice("ОТЧАЯНИЕ: герой движется ×0.7");
                Debug.Log($"[HeroMood] отчаяние: настроение {_mood:0}");
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _mood = 70f;
        _panicUntil = 0f;
        _furyUntil = 0f;
        _despairUntil = 0f;
        _lastBanditsKilled = GameProgress.BanditsKilled;
    }

    /// <summary>T-020: детерминированная установка настроения (для теста -moodcrisistest).</summary>
    public static void DebugSetMood(float value) => _mood = Mathf.Clamp(value, 0f, 100f);
}

/// <summary>
/// T-020: драйвер настроения — вызывает HeroMood.Tick каждый кадр (вешается на игроке).
/// </summary>
public class HeroMoodDriver : MonoBehaviour
{
    private void Update()
    {
        HeroMood.Tick(Time.deltaTime);
    }
}