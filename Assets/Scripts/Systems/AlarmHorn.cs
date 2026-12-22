using UnityEngine;

/// <summary>
/// T-122: Рог тревоги и подкрепления (Mount & Blade). При обнаружении героя бандиты трубят
/// в рог и зовут соседний патруль; рог можно выбить или украсть, чтобы сорвать подкрепление.
/// Упрощённо:
/// — AlarmHorn.Blown(): рог затрубил (подкрепление вызвано);
/// — HornSnatched(): рог выбит/украден (подкрепление не вызвано);
/// — счётчики: HornBlows, HornSnatched, ReinforcementsCalled.
/// </summary>
public static class AlarmHorn
{
    private static int _hornBlows;
    private static int _hornSnatched;
    private static int _reinforcementsCalled;

    /// <summary>Кличей затрубено.</summary>
    public static int HornBlows => _hornBlows;
    /// <summary>Рогов выбито/украдено.</summary>
    public static int HornsSnatched => _hornSnatched;
    /// <summary>Подкреплений вызвано.</summary>
    public static int ReinforcementsCalled => _reinforcementsCalled;

    /// <summary>T-122: бандит затрубил в рог. Возвращает true, если подкрепление вызвано.</summary>
    public static bool Blown()
    {
        _hornBlows++;
        _reinforcementsCalled++;
        ControlsHint.Notice("📯 Бандиты затрубили в рог тревоги!");
        Debug.Log($"[AlarmHorn] рог затрубен #{_hornBlows}, подкрепление #{_reinforcementsCalled}");
        return true;
    }

    /// <summary>T-122: рог выбит/украден — подкрепление не вызвано.</summary>
    public static void Snatched()
    {
        _hornSnatched++;
        ControlsHint.Notice("🎺 Рог тревоги захвачен!");
        Debug.Log($"[AlarmHorn] рог захвачен #{_hornSnatched}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _hornBlows = 0;
        _hornSnatched = 0;
        _reinforcementsCalled = 0;
    }
}