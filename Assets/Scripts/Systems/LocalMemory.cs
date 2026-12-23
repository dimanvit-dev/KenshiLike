using UnityEngine;

/// <summary>
/// T-186: Местная память и репутация жителей (Red Dead Redemption 2). Жители конкретных
/// городов и лагерей запоминают поступки героя: меняются реплики, цены, помощь и готовность
/// давать поручения. Упрощённо:
/// — LocalMemory.NoteAction(city, action): действие в городе (репутация ±);
/// — счётчики: Reputation, byCity.
/// </summary>
public static class LocalMemory
{
    private static System.Collections.Generic.Dictionary<string, int> _reputation = new System.Collections.Generic.Dictionary<string, int>();

    /// <summary>Репутация в городе.</summary>
    public static int GetReputation(string city)
    {
        if (_reputation.ContainsKey(city)) return _reputation[city];
        return 0;
    }

    /// <summary>T-186: действие в городе. Возвращает true, если репутация изменилась.</summary>
    public static bool NoteAction(string city, int delta)
    {
        if (!_reputation.ContainsKey(city)) _reputation[city] = 0;
        _reputation[city] += delta;
        Debug.Log($"[LocalMemory] репутация в «{city}»: {_reputation[city]}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _reputation.Clear();
    }
}