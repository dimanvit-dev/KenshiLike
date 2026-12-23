using UnityEngine;

/// <summary>
/// T-185: Живые города: уличные сценки (Red Dead Redemption 2). В городах происходят
/// короткие сценки: драки, кражи, торг, ссоры стражи; можно вмешаться, помочь, разнять или
/// просто наблюдать за последствиями. Упрощённо:
/// — StreetScenes.Witness(type): стать свидетелем сценки (драка/кража/торг);
/// — эффект: вмешательство/помощь (счётчик);
/// — счётчики: Witnessed, Intervened.
/// </summary>
public static class StreetScenes
{
    public enum SceneType { Fight, Theft, Argument }

    private static int _witnessed;
    private static int _intervened;
    private static int _byType;

    /// <summary>Сценок目睹 (witnessed).</summary>
    public static int Witnessed => _witnessed;
    /// <summary>Вмешательств.</summary>
    public static int Intervened => _intervened;

    /// <summary>T-185: стать свидетелем. Возвращает true, если вмешательство состоялось.</summary>
    public static bool Witness(SceneType type)
    {
        _witnessed++;

        // Шанс 60%: вмешательство
        if (Random.value < 0.6f)
        {
            _intervened++;
            ControlsHint.Notice($"👀 Сценка: вмешательство ({type})");
            Debug.Log($"[StreetScenes] вмешательство #{_intervened}: {type}");
            return true;
        }

        Debug.Log($"[StreetScenes] наблюдение: {type}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _witnessed = 0;
        _intervened = 0;
        _byType = 0;
    }
}