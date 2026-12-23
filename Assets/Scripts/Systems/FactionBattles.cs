using UnityEngine;

/// <summary>
/// T-208: Полевые битвы фракций (Mount & Blade). Армии фракций сходятся в открытом
/// поле; герой может примкнуть к любой стороне, а исход меняет контроль над регионом
/// и цены. Упрощённо:
/// — FactionBattles.Join(side): примкнуть к стороне (шанс победы 50%);
/// — счётчики: Joined, Won.
/// </summary>
public static class FactionBattles
{
    private static int _joined;
    private static int _won;
    private static int _lost;
    private static int _reputationChange;

    /// <summary>Битв принято.</summary>
    public static int Joined => _joined;
    /// <summary>Побед одержано.</summary>
    public static int Won => _won;
    /// <summary>Поражений.</summary>
    public static int Lost => _lost;
    /// <summary>Изменение репутации.</summary>
    public static int ReputationChange => _reputationChange;

    /// <summary>T-208: примкнуть к стороне. Возвращает true, если победа (50%).</summary>
    public static bool Join(string side)
    {
        _joined++;
        ControlsHint.Notice($"⚔️ Битва: примкнул к {side}");
        Debug.Log($"[FactionBattles] битва #{_joined}: сторона {side}");

        if (Random.value < 0.5f)
        {
            _won++;
            _reputationChange += 5;
            ControlsHint.Notice("🏆 Победа в битве!");
            Debug.Log($"[FactionBattles] победа #{_won}");
            return true;
        }

        _lost++;
        _reputationChange -= 3;
        ControlsHint.Notice("💀 Поражение в битве");
        Debug.Log($"[FactionBattles] поражение #{_lost}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _joined = 0;
        _won = 0;
        _lost = 0;
        _reputationChange = 0;
    }
}