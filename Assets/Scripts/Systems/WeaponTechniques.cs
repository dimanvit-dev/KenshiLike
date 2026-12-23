using UnityEngine;

/// <summary>
/// T-253: Особые приёмы оружия (Kenshi/Bannerlord). Рывок щитом, подсечка и круговой
/// удар изучаются по книгам и зависят от типа оружия и навыка; у каждого приёма своя
/// стойка и расход сил. Упрощённо:
/// — WeaponTechniques.Learn(): изучить приём по книге;
/// — счётчики: Learned.
/// </summary>
public static class WeaponTechniques
{
    private static int _learned;

    /// <summary>Приёмов изучено.</summary>
    public static int Learned => _learned;

    /// <summary>T-253: изучить приём по книге.</summary>
    public static void Learn()
    {
        _learned++;
        ControlsHint.Notice("⚔️ Особый приём изучен");
        Debug.Log($"[WeaponTechniques] приём #{_learned}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _learned = 0;
    }
}