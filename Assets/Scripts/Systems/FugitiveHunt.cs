using UnityEngine;

/// <summary>
/// T-272: Охота на беглых преступников (Bannerlord). Город объявляет розыск беглеца;
/// его можно найти, поймать живьём и сдать за награду или убить, получив меньше и
/// испортив репутацию. Упрощённо:
/// — FugitiveHunt.CaptureAlive(): сдать живьём (полная награда);
/// — FugitiveHunt.Kill(): убить (меньше награды, −репутация);
/// — счётчики: CapturedAlive, Killed.
/// </summary>
public static class FugitiveHunt
{
    private static int _capturedAlive;
    private static int _killed;

    /// <summary>Сдано живьём.</summary>
    public static int CapturedAlive => _capturedAlive;
    /// <summary>Убито.</summary>
    public static int Killed => _killed;

    /// <summary>T-272: сдать беглеца живьём.</summary>
    public static void CaptureAlive()
    {
        _capturedAlive++;
        int gold = Random.Range(30, 80);
        Inventory.Add("золото", gold, false);
        ControlsHint.Notice($"⛓️ Беглец сдан живьём: +{gold} золота");
        Debug.Log($"[FugitiveHunt] сдача #{_capturedAlive}: +{gold}");
    }

    /// <summary>T-272: убить беглеца.</summary>
    public static void Kill()
    {
        _killed++;
        int gold = Random.Range(10, 30);
        Inventory.Add("золото", gold, false);
        ControlsHint.Notice($"💀 Беглец убит: +{gold} золота, −репутация");
        Debug.Log($"[FugitiveHunt] убийство #{_killed}: +{gold}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _capturedAlive = 0;
        _killed = 0;
    }
}