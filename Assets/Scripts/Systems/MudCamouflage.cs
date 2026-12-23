using UnityEngine;

/// <summary>
/// T-247: Маскировка грязью и травой (Kenshi). Грязь, трава и ветки на одежде снижают
/// заметность на открытой местности и в кустах; маскировка смывается дождём и водой.
/// Упрощённо:
/// — MudCamouflage.Apply(): маскировка (скрытность +);
/// — счётчики: Applied, Washed.
/// </summary>
public static class MudCamouflage
{
    private static int _applied;
    private static int _washed;

    /// <summary>Маскировок наложено.</summary>
    public static int Applied => _applied;
    /// <summary>Маскировок смыто.</summary>
    public static int Washed => _washed;

    /// <summary>T-247: наложить маскировку.</summary>
    public static void Apply()
    {
        _applied++;
        ControlsHint.Notice("🌿 Маскировка: заметность снижена");
        Debug.Log($"[MudCamouflage] маскировка #{_applied}");
    }

    /// <summary>T-247: маскировка смыта дождём.</summary>
    public static void NoteWashed()
    {
        _washed++;
        Debug.Log($"[MudCamouflage] смыто #{_washed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _applied = 0;
        _washed = 0;
    }
}