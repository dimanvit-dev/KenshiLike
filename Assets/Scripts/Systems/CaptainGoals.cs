using UnityEngine;

/// <summary>
/// T-275: Личные цели капитанов (Bannerlord). У капитанов есть собственные цели — стать
/// главарём, отомстить или разбогатеть; герой может помочь или помешать, меняя их
/// поведение. Упрощённо:
/// — CaptainGoals.Help(): помочь капитану;
/// — CaptainGoals.Obstruct(): помешать;
/// — счётчики: Helped, Obstructed.
/// </summary>
public static class CaptainGoals
{
    private static int _helped;
    private static int _obstructed;

    /// <summary>Помощь оказана.</summary>
    public static int Helped => _helped;
    /// <summary>Помешано.</summary>
    public static int Obstructed => _obstructed;

    /// <summary>T-275: помочь капитану в его цели.</summary>
    public static void Help()
    {
        _helped++;
        Debug.Log($"[CaptainGoals] помощь #{_helped}");
    }

    /// <summary>T-275: помешать капитану.</summary>
    public static void Obstruct()
    {
        _obstructed++;
        Debug.Log($"[CaptainGoals] помеха #{_obstructed}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _helped = 0;
        _obstructed = 0;
    }
}