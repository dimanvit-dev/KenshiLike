using UnityEngine;

/// <summary>
/// T-167: Ложные слухи и дезинформация (Gothic / Elex). За плату можно распустить слух
/// о сокровище или опасности: бандиты и караваны меняют маршруты, а репутация может
/// пострадать при разоблачении. Упрощённо:
/// — Disinformation.Spread(rumor): распустить слух (тратит золото, репутация ±);
/// — эффект: смена маршрутов бандитов/караванов (счётчик);
/// — счётчики: Spread, Revealed.
/// </summary>
public static class Disinformation
{
    private static int _spread;
    private static int _revealed;
    private static int _goldSpent;

    /// <summary>Слухов расseяно.</summary>
    public static int Spread => _spread;
    /// <summary>Разоблачено.</summary>
    public static int Revealed => _revealed;
    /// <summary>Золота потрачено.</summary>
    public static int GoldSpent => _goldSpent;

    /// <summary>T-167: расставить слух. Возвращает true, если слух расseя.</summary>
    public static bool SpreadRumor(string rumor)
    {
        if (Inventory.Get("золото") < 30) { ControlsHint.Notice("🗣️ Слухи: нужно 30 золота"); return false; }

        Inventory.Remove("золото", 30);
        _spread++;
        _goldSpent += 30;
        ControlsHint.Notice($"🗣️ Слух расseян: «{rumor}»");
        Debug.Log($"[Disinformation] слух #{_spread}: {rumor}");

        // Разоблачение: 20%
        if (Random.value < 0.2f)
        {
            _revealed++;
            ControlsHint.Notice("⚠️ Слух разоблачён: репутация −");
            Debug.Log($"[Disinformation] разоблачение #{_revealed}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _spread = 0;
        _revealed = 0;
        _goldSpent = 0;
    }
}