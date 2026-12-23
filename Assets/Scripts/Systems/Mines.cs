using UnityEngine;

/// <summary>
/// T-139: Заброшенные шахты и рудники (The Long Dark). Старые шахты с тележками, лифтами,
/// обвалами и богатыми жилами; можно спускаться по уровням, находить ресурсы и опасности.
/// Упрощённо:
/// — Mines.Explore(): исследование шахты (уровни, ресурсы, опасности);
/// — счётчики: Explored, Levels, ResourcesFound, Dangers.
/// </summary>
public static class Mines
{
    private static int _explored;
    private static int _levels;
    private static int _resourcesFound;
    private static int _dangers;

    /// <summary>Шахт исследовано.</summary>
    public static int Explored => _explored;
    /// <summary>Уровней пройдено.</summary>
    public static int Levels => _levels;
    /// <summary>Ресурсов найдено.</summary>
    public static int ResourcesFound => _resourcesFound;
    /// <summary>Опасностей.</summary>
    public static int Dangers => _dangers;

    /// <summary>T-139: исследовать шахту. Возвращает true, если вход удался.</summary>
    public static bool Explore()
    {
        _explored++;
        _levels++;
        ControlsHint.Notice("⛏️ Шахта: спуск на уровень " + _levels);
        Debug.Log($"[Mines] исследование #{_explored}, уровень {_levels}");

        // Ресурсы: железо, медь (упрощённо: +2)
        Inventory.Add("железо", 1, false);
        Inventory.Add("камень", 1, false);
        _resourcesFound += 2;

        // Опасность: обвал 25%
        if (Random.value < 0.25f)
        {
            _dangers++;
            ControlsHint.Notice("⚠️ Обвал в шахте!");
            Debug.Log($"[Mines] опасность #{_dangers}");
        }
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _explored = 0;
        _levels = 0;
        _resourcesFound = 0;
        _dangers = 0;
    }
}