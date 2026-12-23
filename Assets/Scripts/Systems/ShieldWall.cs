using UnityEngine;

/// <summary>
/// T-215: Стена щитов (Bannerlord). Активное построение смыкает щиты: снижает урон
/// спереди и сбивает с ног набегающих, но отряд медленнее двигается и уязвим с флангов.
/// Упрощённо:
/// — ShieldWall.Activate(): активировать стену щитов;
/// — счётчики: Activated.
/// </summary>
public static class ShieldWall
{
    private static int _activated;

    /// <summary>Стен щитов активировано.</summary>
    public static int Activated => _activated;

    /// <summary>T-215: активировать стену щитов.</summary>
    public static void Activate()
    {
        _activated++;
        ControlsHint.Notice("🛡️ Стена щитов!");
        Debug.Log($"[ShieldWall] стена #{_activated}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _activated = 0;
    }
}