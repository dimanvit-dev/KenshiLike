using UnityEngine;

/// <summary>
/// T-256: Тьма пещер и свет (Kenshi). В пещерах и ночью без факела или фонаря видно
/// лишь на пару шагов; темнота скрывает ловушки, обрывы и врагов, а свет привлекает
/// внимание. Упрощённо:
/// — CaveDarkness.EnterDark(): войти в тьму (скрытность +);
/// — счётчики: EnteredDark, Lit.
/// </summary>
public static class CaveDarkness
{
    private static int _enteredDark;
    private static int _lit;

    /// <summary>Вошло в тьму.</summary>
    public static int EnteredDark => _enteredDark;
    /// <summary>Освещено.</summary>
    public static int Lit => _lit;

    /// <summary>T-256: войти в тьму.</summary>
    public static void EnterDark()
    {
        _enteredDark++;
        ControlsHint.Notice("🌑 Тьма: видно лишь на пару шагов");
        Debug.Log($"[CaveDarkness] тьма #{_enteredDark}");
    }

    /// <summary>T-256: осветить пещеру.</summary>
    public static void Light()
    {
        _lit++;
        Debug.Log($"[CaveDarkness] свет #{_lit}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _enteredDark = 0;
        _lit = 0;
    }
}