using UnityEngine;

/// <summary>
/// T-021: Температура, холод и болезни (RimWorld). Шкала тепла 0..100 (старт 70):
/// холодная ночь и буря отнимают тепло, костёр/факел и тёплая одежда (кожа и лучше)
/// возвращают. Дебаффы: холод (&lt; 25: «простуда» — скорость ×0.85, реген ×0.5),
/// обморожение (&lt; 10: скорость ×0.7). Согревание у костра лечит простуду само.
/// Жара днём (+0.5/с к теплу до 70) — комфортна, штрафа нет.
/// T-093 (The Long Dark): при тепле 0 — обморожение бьёт по здоровью (−1 HP раз в 5 с).
/// </summary>
public static class Temperature
{
    private static float _warmth = 70f;      // 0..100
    private static float _coldSince;          // время с момента похолодания (< 25)
    private static bool _wasCooled;           // для уведомления
    private static float _lastFreezeDamage;   // T-093: время последнего урона от обморожения

    /// <summary>Текущее тепло 0..100.</summary>
    public static float Warmth => _warmth;
    /// <summary>Простуда: тепло &lt; 25 дольше 5 с.</summary>
    public static bool IsChilled => _warmth < 25f;
    /// <summary>Обморожение: тепло &lt; 10.</summary>
    public static bool IsFrozen => _warmth < 10f;

    /// <summary>Множитель скорости от холода (T-021).</summary>
    public static float MoveMultiplier => IsFrozen ? 0.7f : (IsChilled ? 0.85f : 1f);
    /// <summary>Множитель регена от холода (T-021): простуда замедляет заживление ×0.5.</summary>
    public static float RegenMultiplier => IsChilled ? 0.5f : 1f;

    /// <summary>Текст статуса для HUD.</summary>
    public static string StatusText
    {
        get
        {
            if (IsFrozen) return "ОБОРОЖЕНИЕ — скорость ×0.7, ищи костёр!";
            if (IsChilled) return "ПРОСТУДА — скорость ×0.85, согрейся у костра";
            return "";
        }
    }

    /// <summary>Вызывается каждый кадр из TemperatureDriver.</summary>
    public static void Tick(float dt)
    {
        float delta = 0f;

        // Ночь холодит; буря — сильнее
        if (DayNightCycle.IsNight) delta -= 2f;
        if (DayNightCycle.IsStormNow) delta -= 1f;

        // Костёр/факел рядом (≤ 6 м) согревает
        var player = GameObject.Find("Player");
        if (player != null && Torch.TryGetNearestFire(player.transform.position, out _, out float fireDist) && fireDist <= 6f)
            delta += 4f;

        // Тёплая одежда (кожа и лучше: Reduction ≥ 0.15) медленно согревает
        var armor = Equipment.Armor;
        if (armor != null && armor.Reduction >= 0.15f) delta += 0.5f;
        if (Equipment.ArmorId == "cloak") delta += 0.3f; // T-058: плащ — защита от холода
        delta += Seasons.TempBonus; // T-060: сезоны (зима холоднее, лето теплее)

        // Днём тепло возвращается к 70
        if (!DayNightCycle.IsNight && _warmth < 70f) delta += 0.5f;

        _warmth = Mathf.Clamp(_warmth + delta * dt, 0f, 100f);

        // T-093: полное обморожение бьёт по здоровью — −1 HP раз в 5 с
        if (_warmth <= 0f && Time.time - _lastFreezeDamage >= 5f)
        {
            _lastFreezeDamage = Time.time;
            FallInjuries.NoteFrost(); // T-097: травма от обморожения
            var playerGo = GameObject.Find("Player");
            var combat = playerGo != null ? playerGo.GetComponent<SwordCombat>() : null;
            if (combat != null) combat.TakeDamage(1f);
            Debug.Log($"[Temperature] обморожение: −1 HP (тепло {_warmth:0})");
        }

        // Уведомление о похолодании (один раз)
        if (IsChilled && !_wasCooled)
        {
            _wasCooled = true;
            _coldSince = Time.time;
            ControlsHint.Notice("Холодно: герой мёрзнет — нужна тёплая одежда или костёр");
            Debug.Log($"[Temperature] похолодание: тепло {_warmth:0}");
        }
        else if (!IsChilled && _wasCooled)
        {
            _wasCooled = false;
            ControlsHint.Notice("Тепло восстановилось");
            Debug.Log($"[Temperature] согрелся: тепло {_warmth:0}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _warmth = 70f;
        _wasCooled = false;
        _lastFreezeDamage = 0f; // T-093
    }

    /// <summary>T-021: детерминированная установка тепла (для теста -tempcoldtest).</summary>
    public static void DebugSetWarmth(float value) => _warmth = Mathf.Clamp(value, 0f, 100f);
}

/// <summary>
/// T-021: драйвер температуры — вызывает Temperature.Tick каждый кадр (вешается на игроке).
/// </summary>
public class TemperatureDriver : MonoBehaviour
{
    private void Update()
    {
        Temperature.Tick(Time.deltaTime);
    }
}