using UnityEngine;

/// <summary>
/// T-134: Пещеры и подземные биомы (The Long Dark). В скалах и руинах открываются входы
/// в пещеры с рудой, грибами, подземными реками и опасностями. Упрощённо:
/// — Caves.Enter(): вход в пещеру (спавн ресурсов/опасностей);
/// — пещера даёт: руду, грибы, воду; риск: обвалы, мутанты;
/// — счётчики: Entered, ResourcesFound, Dangers.
/// </summary>
public static class Caves
{
    private static int _entered;
    private static int _resourcesFound;
    private static int _dangers;

    /// <summary>Входов в пещеры.</summary>
    public static int Entered => _entered;
    /// <summary>Ресурсов найдено.</summary>
    public static int ResourcesFound => _resourcesFound;
    /// <summary>Опасностей (encounter).</summary>
    public static int Dangers => _dangers;

    /// <summary>T-134: войти в пещеру. Возвращает true, если вход успешен.</summary>
    public static bool Enter()
    {
        _entered++;
        ControlsHint.Notice("🕳️ Пещера: вход");
        Debug.Log($"[Caves] вход #{_entered}");

        // Ресурсы: руда, грибы, вода (упрощённо: +1 каждый)
        Inventory.Add("железо", 1, false);
        Inventory.Add("лечебная трава", 1, false);
        Inventory.Add("вода", 1, false);
        _resourcesFound += 3;

        // Опасность: 30% (обвал/мутант)
        if (Random.value < 0.3f)
        {
            _dangers++;
            ControlsHint.Notice("⚠️ Опасность в пещере!");
            Debug.Log($"[Caves] опасность #{_dangers}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _entered = 0;
        _resourcesFound = 0;
        _dangers = 0;
    }
}