using UnityEngine;

/// <summary>
/// T-169: Ночной режим городов и ворота (Gothic / Elex). Ночью ворота городов запираются,
/// рынок закрывается, стража меняется; попасть внутрь можно по пропуску, взятке или тайному
/// проходу. Упрощённо:
/// — NightGates.Enter(city): войти ночью (шанс 50%: пропуск/взятка/тайный проход);
/// — счётчики: Attempts, Entered.
/// </summary>
public static class NightGates
{
    private static int _attempts;
    private static int _entered;

    /// <summary>Попыток входа.</summary>
    public static int Attempts => _attempts;
    /// <summary>Вошли ночью.</summary>
    public static int Entered => _entered;

    /// <summary>T-169: войти в город ночью. Возвращает true, если вошли.</summary>
    public static bool Enter(string city)
    {
        _attempts++;

        if (Random.value < 0.5f)
        {
            _entered++;
            ControlsHint.Notice($"🌙 Ночью в «{city}» пройшли: пропуск/взятка/тайный проход");
            Debug.Log($"[NightGates] вход #{_entered}: {city}");
            return true;
        }

        ControlsHint.Notice("⛔ Ворота заперты: не вошли");
        Debug.Log($"[NightGates] отказ #{_attempts}: {city}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _attempts = 0;
        _entered = 0;
    }
}