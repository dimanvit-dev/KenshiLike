using UnityEngine;

/// <summary>
/// T-254: Сны и предчувствия (Kenshi/Bannerlord). Сон в разных местах — у костра,
/// в пещере, в городе — даёт сны и видения с подсказками о тайниках, опасностях
/// или судьбе спутников. Упрощённо:
/// — Dreams.Sleep(): уснуть (шанс видения 50%);
/// — счётчики: Slept, Visions.
/// </summary>
public static class Dreams
{
    private static int _slept;
    private static int _visions;

    /// <summary>Снов видно.</summary>
    public static int Slept => _slept;
    /// <summary>Видений.</summary>
    public static int Visions => _visions;

    /// <summary>T-254: уснуть. Возвращает true, если было видение (50%).</summary>
    public static bool Sleep()
    {
        _slept++;
        if (Random.value < 0.5f)
        {
            _visions++;
            ControlsHint.Notice("💤 Сон: видение о тайнике...");
            Debug.Log($"[Dreams] видение #{_visions}");
            return true;
        }
        Debug.Log("[Dreams] сон без снов");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _slept = 0;
        _visions = 0;
    }
}