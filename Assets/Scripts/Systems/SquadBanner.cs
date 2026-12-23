using UnityEngine;

/// <summary>
/// T-115: Знамя и герб отряда (Mount & Blade). Можно выбрать цвет и символ знамени;
/// знамя поднимает мораль спутников рядом, видно на карте и в лагере, влияет на узнаваемость.
/// Упрощённо:
/// — SquadBanner.SetSymbol(symbol): выбрать символ (волк, меч, башня, дракон);
/// — знамя даёт +10% морали спутникам рядом (HeroMood.DamageMultiplier ×1.1);
/// — узнаваемость: счётчик Recognitions (NPC узнают отряд).
/// </summary>
public static class SquadBanner
{
    private static string _symbol;
    private static int _recognitions;
    private static bool _raised; // знамя поднято в лагере?

    private static readonly string[] Symbols = { "волк", "меч", "башня", "дракон" };

    /// <summary>Текущий символ знамени.</summary>
    public static string Symbol => _symbol ?? "(нет)";
    /// <summary>Узнаваемостей.</summary>
    public static int Recognitions => _recognitions;
    /// <summary>Знамя поднято?</summary>
    public static bool IsRaised => _raised;

    /// <summary>T-115: выбрать символ знамени.</summary>
    public static void SetSymbol(string symbol)
    {
        _symbol = symbol;
        ControlsHint.Notice($"🚩 Знамя отряда: {symbol}");
        Debug.Log($"[SquadBanner] символ знамени: {symbol}");
    }

    /// <summary>T-115: поднять знамя в лагере (мораль +10%).</summary>
    public static void Raise()
    {
        _raised = true;
        _recognitions++;
        ControlsHint.Notice("🚩 Знамя поднято: мораль спутников +10%");
        Debug.Log($"[SquadBanner] знамя поднято #{_recognitions}");
    }

    /// <summary>T-115: опустить знамя.</summary>
    public static void Lower()
    {
        _raised = false;
        Debug.Log("[SquadBanner] знамя опущено");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _symbol = null;
        _recognitions = 0;
        _raised = false;
    }
}