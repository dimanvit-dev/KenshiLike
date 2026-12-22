using UnityEngine;

/// <summary>
/// T-083: Сбор армии на штурм лагеря (Shadow of Mordor / War). Можно собрать союзников,
/// наёмников или пленных для масштабного штурма крупного лагеря. Упрощённо:
/// — учёт собранной армии: союзники (AlliedReinforcements, T-008), наёмники (NamedMercenaries),
///   пленные-новобранцы (BuyPrisoner);
/// — ArmySize = allies + mercs + prisoners; при штурме лагеря армия помогает боём (бонус урона
///   по лагерю читается CampSiege/DebugHooks — упрощённо: счётчик и уведомление);
/// — счётчики сбрасываются при новой игре.
/// </summary>
public static class AssaultArmy
{
    private static int _allies;
    private static int _mercs;
    private static int _prisoners;

    /// <summary>Размер армии (союзники + наёмники + пленные-новобранцы).</summary>
    public static int ArmySize => _allies + _mercs + _prisoners;
    /// <summary>Сколько союзников в армии.</summary>
    public static int Allies => _allies;
    /// <summary>Сколько наёмников в армии.</summary>
    public static int Mercs => _mercs;
    /// <summary>Сколько пленных-новобранцев в армии.</summary>
    public static int Prisoners => _prisoners;

    /// <summary>T-083: союзник вступил в армию (вызывается из AlliedReinforcements).</summary>
    public static void NoteAlly() => _allies++;
    /// <summary>T-083: наёмник вступил в армию (вызывается из NamedMercenaries).</summary>
    public static void NoteMerc() => _mercs++;
    /// <summary>T-083: пленный-новобранец в армии (вызывается из BuyPrisoner).</summary>
    public static void NotePrisoner() => _prisoners++;

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _allies = 0;
        _mercs = 0;
        _prisoners = 0;
    }
}