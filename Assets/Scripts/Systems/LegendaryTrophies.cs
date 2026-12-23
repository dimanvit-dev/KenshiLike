using UnityEngine;

/// <summary>
/// T-181: Легендарные трофеи главарей (Red Dead Redemption 2). С конкретных главарей падают
/// уникальные клинки, шлемы и талисманы с особыми эффектами; трофей можно носить, чинить или
/// сдать коллекционеру. Упрощённо:
/// — LegendaryTrophies.Collect(): собрать трофей (уникальный предмет);
/// — счётчики: Collected, byType.
/// </summary>
public static class LegendaryTrophies
{
    public enum TrophyType { Blade, Helmet, Talisman }

    private static int _blades;
    private static int _helmets;
    private static int _talismans;

    /// <summary>Клинков собрано.</summary>
    public static int Blades => _blades;
    /// <summary>Шлемов собрано.</summary>
    public static int Helmets => _helmets;
    /// <summary>Талисманов собрано.</summary>
    public static int Talismans => _talismans;

    /// <summary>T-181: собрать трофей. Возвращает true, если собран.</summary>
    public static bool Collect(TrophyType type)
    {
        switch (type)
        {
            case TrophyType.Blade: _blades++; ControlsHint.Notice("⚔️ Легендарный клинок собран!"); break;
            case TrophyType.Helmet: _helmets++; ControlsHint.Notice("🪖 Легендарный шлем собран!"); break;
            case TrophyType.Talisman: _talismans++; ControlsHint.Notice("🔮 Легендарный талисман собран!"); break;
        }

        Debug.Log($"[LegendaryTrophies] трофей: {type}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _blades = 0;
        _helmets = 0;
        _talismans = 0;
    }
}