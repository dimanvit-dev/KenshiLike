using UnityEngine;

/// <summary>
/// T-191: Настольные игры в тавернах (The Long Dark). В тавернах можно сыграть в кости
/// или карты со ставками против NPC; победа приносит золото и слухи, а проигрыш — убыток
/// и репутацию игрока. Упрощённо:
/// — TavernGames.Play(): сыграть (шанс победы 40%);
/// — счётчики: Played, Won.
/// </summary>
public static class TavernGames
{
    private static int _played;
    private static int _won;
    private static int _lost;

    /// <summary>Игр сыграно.</summary>
    public static int Played => _played;
    /// <summary>Побед одержано.</summary>
    public static int Won => _won;
    /// <summary>Поражений.</summary>
    public static int Lost => _lost;

    /// <summary>T-191: сыграть в игру. Возвращает true, если победа (40%).</summary>
    public static bool Play()
    {
        if (Inventory.Get("золото") < 20) { ControlsHint.Notice("🎲 Игры: нужно 20 золота"); return false; }

        Inventory.Remove("золото", 20);
        _played++;

        if (Random.value < 0.4f)
        {
            _won++;
            int gold = Random.Range(30, 100);
            Inventory.Add("золото", gold, false);
            ControlsHint.Notice($"🎲 Игра выиграна: +{gold} золота!");
            Debug.Log($"[TavernGames] победа #{_won}: +{gold}");
            return true;
        }

        _lost++;
        Debug.Log($"[TavernGames] поражение #{_lost}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _played = 0;
        _won = 0;
        _lost = 0;
    }
}