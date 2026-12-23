using UnityEngine;

/// <summary>
/// T-300: Иглу и снежная хижина (Kenshi/Bannerlord). Из снежных блоков строят
/// иглу или снежную стену для ночлега; укрытие защищает от ветра, дольше держит
/// тепло и помогает переждать буран. Упрощённо:
/// — SnowShelter.Build(): построить иглу/стену;
/// — счётчики: Built.
/// </summary>
public static class SnowShelter
{
    private static int _built;

    /// <summary>Построено укрытий.</summary>
    public static int Built => _built;

    /// <summary>T-300: построить иглу или снежную стену. Возвращает true, если построено.</summary>
    public static bool Build()
    {
        _built++;
        ControlsHint.Notice("🧱 Снежное укрытие построено");
        Debug.Log($"[SnowShelter] укрытие #{_built}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = 0;
    }
}