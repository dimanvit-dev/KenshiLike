using UnityEngine;

/// <summary>
/// T-294: Сушка одежды у костра (Kenshi/Bannerlord). Мокрая одежда теряет тепло
/// и быстрее изнашивается; её сушат у огня, развесив на жердях, но долгий жар
/// портит ткань и кожу. Упрощённо:
/// — ClothesDrying.Dry(): высушить одежду;
/// — счётчики: Dried, Ruined.
/// </summary>
public static class ClothesDrying
{
    private static int _dried;
    private static int _ruined;

    /// <summary>Высушено одежды.</summary>
    public static int Dried => _dried;
    /// <summary>Испорчено жаром.</summary>
    public static int Ruined => _ruined;

    /// <summary>T-294: высушить одежду. Возвращает true, если высушено (80%).</summary>
    public static bool Dry()
    {
        if (Random.value < 0.8f)
        {
            _dried++;
            ControlsHint.Notice("🧥 Одежда высушена");
            Debug.Log($"[ClothesDrying] сушка #{_dried}");
            return true;
        }
        _ruined++;
        Debug.Log("[ClothesDrying] одежда сгорела");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _dried = 0;
        _ruined = 0;
    }
}