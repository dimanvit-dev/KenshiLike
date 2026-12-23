using UnityEngine;

/// <summary>
/// T-274: Многофазные бои главарей (Kenshi/Bannerlord). Главари третьего тира получают
/// несколько фаз боя: ярость, смену приёмов и призыв подкреплений; победа даёт особые
/// трофеи. Упрощённо:
/// — BossPhases.NextPhase(): следующая фаза боя;
/// — счётчики: Phases, Trophies.
/// </summary>
public static class BossPhases
{
    private static int _phases;
    private static int _trophies;

    /// <summary>Фаз пройдено.</summary>
    public static int Phases => _phases;
    /// <summary>Трофеев получено.</summary>
    public static int Trophies => _trophies;

    /// <summary>T-274: следующая фаза боя главаря.</summary>
    public static void NextPhase()
    {
        _phases++;
        ControlsHint.Notice($"⚔️ Фаза главаря #{_phases}: ярость/приёмы/подкрепления");
        Debug.Log($"[BossPhases] фаза #{_phases}");
        // Трофей за каждую 3-ю фазу
        if (_phases % 3 == 0)
        {
            _trophies++;
            ControlsHint.Notice("🏆 Особый трофей главаря!");
            Debug.Log($"[BossPhases] трофей #{_trophies}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _phases = 0;
        _trophies = 0;
    }
}