using UnityEngine;

/// <summary>
/// T-107: Стойки и направленное парирование (Mount & Blade). Герой выбирает стойку
/// (сверху, слева, справа); блок в ту же сторону даёт усиленное парирование и контратаку.
/// Упрощённо:
/// — Stances.Cycle(): переключение стойки (кнопка);
/// — Stance: Down/Left/Right; SwordCombat блокирует — если направление совпадает,
///   парирование ×1.5 и контратака (следующий удар +50%).
/// </summary>
public static class Stances
{
    public enum StanceKind { Down, Left, Right }

    private static StanceKind _current = StanceKind.Down;
    private static int _switches;
    private static int _matchedParries;   // совпало направление стойки с ударом
    private static int _counterAttacks;  // контрударов нанесено

    /// <summary>Текущая стойка.</summary>
    public static StanceKind Current => _current;
    /// <summary>Смен стоек.</summary>
    public static int Switches => _switches;
    /// <summary>Совпавших парирований.</summary>
    public static int MatchedParries => _matchedParries;
    /// <summary>Контрударов.</summary>
    public static int CounterAttacks => _counterAttacks;

    /// <summary>T-107: переключить стойку по кругу.</summary>
    public static void Cycle()
    {
        _current = _current == StanceKind.Down ? StanceKind.Left :
                   _current == StanceKind.Left ? StanceKind.Right : StanceKind.Down;
        _switches++;
        string[] names = { "сверху", "слева", "справа" };
        ControlsHint.Notice($"🛡️ Стойка: {names[(int)_current]}");
        Debug.Log($"[Stances] стойка #{_switches}: {names[(int)_current]}");
    }

    /// <summary>T-107: стойка совпала с направлением атаки врага — усиленное парирование.</summary>
    public static bool MatchParry(StanceKind attackDir)
    {
        if (_current == attackDir)
        {
            _matchedParries++;
            _counterAttacks++;
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _current = StanceKind.Down;
        _switches = 0;
        _matchedParries = 0;
        _counterAttacks = 0;
    }
}