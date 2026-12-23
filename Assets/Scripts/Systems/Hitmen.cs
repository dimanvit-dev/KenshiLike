using UnityEngine;

/// <summary>
/// T-183: Наёмные убийцы от союзников главаря (Red Dead Redemption 2). После расправы над
/// лидером его союзники нанимают убийц; они поджидают в засадах и на дорогах, пока герой не
/// разберётся с заказчиком. Упрощённо:
/// — Hitmen.Ambush(): засада убийц (шанс 50%: успех/провал);
/// — счётчики: Ambushed, Defeated.
/// </summary>
public static class Hitmen
{
    private static int _ambushed;
    private static int _defeated;
    private static int _survived;

    /// <summary>Засады устроено.</summary>
    public static int Ambushed => _ambushed;
    /// <summary>Убийц побеждено.</summary>
    public static int Defeated => _defeated;
    /// <summary>Выжил.</summary>
    public static int Survived => _survived;

    /// <summary>T-183: засада убийц. Возвращает true, если убийцы побеждены (50%).</summary>
    public static bool Ambush()
    {
        _ambushed++;

        if (Random.value < 0.5f)
        {
            _defeated++;
            ControlsHint.Notice("⚔️ Убийцы побеждены!");
            Debug.Log($"[Hitmen] победа #{_defeated}");
            return true;
        }

        _survived++;
        ControlsHint.Notice("💀 Убийцы ранили героя");
        Debug.Log($"[Hitmen] поражение #{_survived}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _ambushed = 0;
        _defeated = 0;
        _survived = 0;
    }
}