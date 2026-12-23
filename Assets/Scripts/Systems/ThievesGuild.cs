using UnityEngine;

/// <summary>
/// T-271: Гильдия воров (Bannerlord). Вступление в гильдию открывает заказы на кражи,
/// скупку краденого и защиту от стражи, но навлекает внимание городских властей.
/// Упрощённо:
/// — ThievesGuild.Join(): вступить в гильдию;
/// — счётчики: Joined, Jobs, Heat.
/// </summary>
public static class ThievesGuild
{
    private static int _joined;
    private static int _jobs;
    private static int _heat;

    /// <summary>Вступивших.</summary>
    public static int Joined => _joined;
    /// <summary>Заказов выполнено.</summary>
    public static int Jobs => _jobs;
    /// <summary>Подозрений властей.</summary>
    public static int Heat => _heat;

    /// <summary>T-271: вступить в гильдию воров.</summary>
    public static void Join()
    {
        _joined++;
        ControlsHint.Notice("🗝️ Вступление в гильдию воров");
        Debug.Log($"[ThievesGuild] вступление #{_joined}");
    }

    /// <summary>T-271: выполнить заказ гильдии.</summary>
    public static void NoteJob()
    {
        _jobs++;
        _heat++;
        Debug.Log($"[ThievesGuild] заказ #{_jobs}, подозрение #{_heat}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _joined = 0;
        _jobs = 0;
        _heat = 0;
    }
}