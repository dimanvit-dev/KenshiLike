using UnityEngine;

/// <summary>
/// T-216: Разведка перед боем (Kenshi/Bannerlord). Разведчик или захваченный язык
/// раскрывает состав врага и его позиции, давая бонус к засаде и возможность выбрать
/// поле боя. Упрощённо:
/// — Scouting.Recon(): провести разведку;
/// — счётчики: Revealed.
/// </summary>
public static class Scouting
{
    private static int _revealed;

    /// <summary>Разведок проведено.</summary>
    public static int Revealed => _revealed;

    /// <summary>T-216: провести разведку.</summary>
    public static void Recon()
    {
        _revealed++;
        ControlsHint.Notice("🔭 Разведка: состав врага раскрыт");
        Debug.Log($"[Scouting] разведка #{_revealed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _revealed = 0;
    }
}