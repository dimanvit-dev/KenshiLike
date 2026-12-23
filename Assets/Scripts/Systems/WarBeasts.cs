using UnityEngine;

/// <summary>
/// T-280: Боевые звери лагерей (Kenshi/Bannerlord). Бандиты держат и выпускают на врага
/// волков и псов; можно перерезать поводки, переманить зверей или отпугнуть их огнём.
/// Упрощённо:
/// — WarBeasts.CutLeash(): перерезать поводки;
/// — счётчики: LeashesCut, BeastsTamed.
/// </summary>
public static class WarBeasts
{
    private static int _leashesCut;
    private static int _beastsTamed;

    /// <summary>Поводков перерезано.</summary>
    public static int LeashesCut => _leashesCut;
    /// <summary>Зверей переманено.</summary>
    public static int BeastsTamed => _beastsTamed;

    /// <summary>T-280: перерезать поводки зверя.</summary>
    public static void CutLeash()
    {
        _leashesCut++;
        ControlsHint.Notice("🐺 Поводки перерезаны — зверь на свободе!");
        Debug.Log($"[WarBeasts] поводок #{_leashesCut}");
    }

    /// <summary>T-280: переманить зверя.</summary>
    public static void TameBeast()
    {
        _beastsTamed++;
        ControlsHint.Notice("🐕 Зверь переманен на сторону героя");
        Debug.Log($"[WarBeasts] приручение #{_beastsTamed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _leashesCut = 0;
        _beastsTamed = 0;
    }
}