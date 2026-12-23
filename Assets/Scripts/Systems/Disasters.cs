using UnityEngine;

/// <summary>
/// T-223: Засуха и наводнения (Kenshi/Bannerlord). Засуха обмеляет пруды и губит
/// урожай, а наводнения затапливают низины и дороги; цены и маршруты меняются,
/// нужны помощь и убежища. Упрощённо:
/// — Disasters.Trigger(type): запустить бедствие;
/// — счётчики: Droughts, Floods.
/// </summary>
public static class Disasters
{
    public enum DisasterType { Drought, Flood }

    private static int _droughts;
    private static int _floods;

    /// <summary>Засух пережито.</summary>
    public static int Droughts => _droughts;
    /// <summary>Наводнений пережито.</summary>
    public static int Floods => _floods;

    /// <summary>T-223: запустить бедствие.</summary>
    public static void Trigger(DisasterType type)
    {
        switch (type)
        {
            case DisasterType.Drought: _droughts++; ControlsHint.Notice("☀️ Засуха: пруды обмелели, урожай погиб"); break;
            case DisasterType.Flood: _floods++; ControlsHint.Notice("🌊 Наводнение: низины и дороги затоплены"); break;
        }
        Debug.Log($"[Disasters] бедствие: {type}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _droughts = 0;
        _floods = 0;
    }
}