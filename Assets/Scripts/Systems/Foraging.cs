using UnityEngine;

/// <summary>
/// T-197: Собирательство и ядовитые растения (The Long Dark). Можно собирать ягоды, коренья
/// и травы, но часть растений ядовита; нужны знания или проба, а отравление лечится травами
/// и отдыхом. Упрощённо:
/// — Foraging.Gather(): собрать растение (шанс 20%: яд);
/// — счётчики: Gathered, Poisoned.
/// </summary>
public static class Foraging
{
    private static int _gathered;
    private static int _poisoned;
    private static int _healed;

    /// <summary>Собрано растений.</summary>
    public static int Gathered => _gathered;
    /// <summary>Отравлено.</summary>
    public static int Poisoned => _poisoned;
    /// <summary>Вылечено.</summary>
    public static int Healed => _healed;

    /// <summary>T-197: собрать растение. Возвращает true, если не ядовито (80%).</summary>
    public static bool Gather()
    {
        _gathered++;

        if (Random.value < 0.2f)
        {
            _poisoned++;
            ControlsHint.Notice("🍄 Ядовитое растение: отравление!");
            Debug.Log($"[Foraging] отравление #{_poisoned}");
            return false;
        }

        Inventory.Add("трава", 1, false);
        ControlsHint.Notice("🌿 Растение собрано: +1 трава");
        Debug.Log($"[Foraging] сбор #{_gathered}");
        return true;
    }

    /// <summary>T-197: вылечиться от отравления (травы + отдых).</summary>
    public static void Heal()
    {
        if (_poisoned > 0)
        {
            _poisoned--;
            _healed++;
            ControlsHint.Notice("🌿 От отравления вылечен");
            Debug.Log($"[Foraging] лечение #{_healed}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _gathered = 0;
        _poisoned = 0;
        _healed = 0;
    }
}