using UnityEngine;

/// <summary>
/// T-135: Руды, плавка и сплавы (The Long Dark). Разные руды плавятся в печи в медь,
/// железо и сталь; сплавы дают оружию и броне разные свойства. Упрощённо:
/// — Smelting.Smel(oreType): плавка руды (железо/медь → сталь);
/// — сплавы: медь (лёгкость), железо (прочность), сталь (урон);
/// — счётчики: Smelted, byType.
/// </summary>
public static class Smelting
{
    public enum OreType { Iron, Copper, Steel }

    private static int _ironSmelted;
    private static int _copperSmelted;
    private static int _steelSmelted;

    /// <summary>Поплавлено железа.</summary>
    public static int IronSmelted => _ironSmelted;
    /// <summary>Поплавлено меди.</summary>
    public static int CopperSmelted => _copperSmelted;
    /// <summary>Поплавлено стали.</summary>
    public static int SteelSmelted => _steelSmelted;

    /// <summary>T-135: расплавить руду. Возвращает true, если успешно.</summary>
    public static bool Smelt(OreType oreType)
    {
        // Требуется руда в инвентаре
        string oreName = oreType == OreType.Iron ? "железо" : oreType == OreType.Copper ? "медь" : "сталь";
        if (Inventory.Get(oreName) < 1) { ControlsHint.Notice($"⚒️ Плавка: нет «{oreName}»"); return false; }

        Inventory.Remove(oreName, 1);

        switch (oreType)
        {
            case OreType.Iron: _ironSmelted++; ControlsHint.Notice("⚒️ Расплавлено железо: +1 слиток"); break;
            case OreType.Copper: _copperSmelted++; ControlsHint.Notice("⚒️ Расплавлена медь: +1 слиток"); break;
            case OreType.Steel: _steelSmelted++; ControlsHint.Notice("⚒️ Расплавлена сталь: +1 слиток"); break;
        }

        Debug.Log($"[Smelting] плавка: {oreType}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _ironSmelted = 0;
        _copperSmelted = 0;
        _steelSmelted = 0;
    }
}