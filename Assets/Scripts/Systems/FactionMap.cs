using UnityEngine;

/// <summary>
/// T-278: Карта влияния фракций (Bannerlord). Динамическая карта показывает зоны
/// контроля, спорные лагеря, маршруты рейдов и союзников; данные обновляются после
/// боёв и захватов. Упрощённо:
/// — FactionMap.Update(): обновить карту влияния;
/// — счётчики: Updates, ZonesTracked.
/// </summary>
public static class FactionMap
{
    private static int _updates;
    private static int _zonesTracked;

    /// <summary>Обновлений карты.</summary>
    public static int Updates => _updates;
    /// <summary>Зон отслеживается.</summary>
    public static int ZonesTracked => _zonesTracked;

    /// <summary>T-278: обновить карту влияния.</summary>
    public static void Update()
    {
        _updates++;
        _zonesTracked++;
        ControlsHint.Notice("🗺️ Карта влияния обновлена");
        Debug.Log($"[FactionMap] обновление #{_updates}, зон={_zonesTracked}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _updates = 0;
        _zonesTracked = 0;
    }
}