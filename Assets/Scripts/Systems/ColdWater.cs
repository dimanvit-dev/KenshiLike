using UnityEngine;

/// <summary>
/// T-193: Холодная вода и переохлаждение вброд (The Long Dark). Переход вброд по холодной
/// воде резко снижает тепло и грозит переохлаждением; нужны сухая одежда, костёр и горячее
/// питьё. Упрощённо:
/// — ColdWater.Cross(): перейти вброд (тепло −, риск переохлаждения);
/// — счётчики: Crossed, Hypothermia.
/// </summary>
public static class ColdWater
{
    private static int _crossed;
    private static int _hypothermia;
    private static float _warmth = 100f;

    /// <summary>Переходов вброд.</summary>
    public static int Crossed => _crossed;
    /// <summary>Переождений.</summary>
    public static int Hypothermia => _hypothermia;
    /// <summary>Тепло тела (0-100).</summary>
    public static float Warmth => _warmth;

    /// <summary>T-193: перейти вброд. Возвращает true, если přešel успешно.</summary>
    public static bool Cross()
    {
        _crossed++;
        _warmth -= 20f; // тепло −20
        ControlsHint.Notice("🥶 Переход вброд: тепло −20");
        Debug.Log($"[ColdWater] переход #{_crossed}: тепло {_warmth:0}");

        if (_warmth <= 0f)
        {
            _hypothermia++;
            ControlsHint.Notice("❄️ Переождение!");
            Debug.Log($"[ColdWater] переождение #{_hypothermia}");
            _warmth = 50f; // восстанавливаем до 50
        }
        return true;
    }

    /// <summary>T-193: согреться (костёр/горячее питьё).</summary>
    public static void WarmUp()
    {
        _warmth = Mathf.Min(100f, _warmth + 30f);
        Debug.Log($"[ColdWater] согревание: тепло {_warmth:0}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _crossed = 0;
        _hypothermia = 0;
        _warmth = 100f;
    }
}