using UnityEngine;

/// <summary>
/// T-292: Огонь без спичек (Kenshi/Bannerlord). Огонь добывают кремнем, трутом
/// или трением; без спичек розжиг занимает время, может не удаться и требует
/// сухого топлива. Упрощённо:
/// — FireWithoutMatches.TryLight(): попытка розжига (шанс 50%);
/// — счётчики: Tried, Lit.
/// </summary>
public static class FireWithoutMatches
{
    private static int _tried;
    private static int _lit;

    /// <summary>Попыток розжига.</summary>
    public static int Tried => _tried;
    /// <summary>Огней розжжено.</summary>
    public static int Lit => _lit;

    /// <summary>T-292: попытаться разжечь огонь. Возвращает true, если розжжено (50%).</summary>
    public static bool TryLight()
    {
        _tried++;
        if (Random.value < 0.5f)
        {
            _lit++;
            ControlsHint.Notice("🔥 Огонь розжжен");
            Debug.Log($"[FireWithoutMatches] огонь #{_lit}");
            return true;
        }
        Debug.Log("[FireWithoutMatches] не вышло");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _tried = 0;
        _lit = 0;
    }
}