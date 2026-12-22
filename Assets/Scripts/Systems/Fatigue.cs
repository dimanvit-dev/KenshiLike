using UnityEngine;

/// <summary>
/// T-128: Сон и усталость (The Long Dark). Бессонные ночи и тяжёлые бои копят усталость
/// и снижают точность и скорость; сон в лагере, комнате или у костра восстанавливает.
/// Упрощённо:
/// — Fatigue.Add(amount): усталость копится (0-100);
/// — при усталости > 70: точность −20%, скорость −20%;
/// — Fatigue.Sleep(): сон восстанавливает (−50 усталости);
/// — счётчики: Sleeps, NightsAwake.
/// </summary>
public static class Fatigue
{
    private static float _fatigue;
    private static int _sleeps;
    private static int _nightsAwake;

    /// <summary>Уровень усталости (0-100).</summary>
    public static float Value => _fatigue;
    /// <summary>Снов.</summary>
    public static int Sleeps => _sleeps;
    /// <summary>Ночей не спал.</summary>
    public static int NightsAwake => _nightsAwake;

    /// <summary>T-128: добавить усталость.</summary>
    public static void Add(float amount)
    {
        _fatigue = Mathf.Clamp01(_fatigue + amount / 100f) * 100f;
        Debug.Log($"[Fatigue] усталость: {_fatigue:0}");
    }

    /// <summary>T-128: точность (1.0 или 0.8 при усталости > 70).</summary>
    public static float AccuracyMultiplier => _fatigue > 70f ? 0.8f : 1.0f;

    /// <summary>T-128: скорость (1.0 или 0.8 при усталости > 70).</summary>
    public static float SpeedMultiplier => _fatigue > 70f ? 0.8f : 1.0f;

    /// <summary>T-128: сон (восстанавливает −50 усталости). Возвращает true, если спал.</summary>
    public static bool Sleep()
    {
        _fatigue = Mathf.Max(0f, _fatigue - 50f);
        _sleeps++;
        ControlsHint.Notice("😴 Сон: усталость −50");
        Debug.Log($"[Fatigue] сон #{_sleeps}: усталость {_fatigue:0}");
        return true;
    }

    /// <summary>T-128: ночь не спал.</summary>
    public static void NoteNightAwake()
    {
        _nightsAwake++;
        Debug.Log($"[Fatigue] ночь не спал #{_nightsAwake}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _fatigue = 0f;
        _sleeps = 0;
        _nightsAwake = 0;
    }
}