using UnityEngine;

/// <summary>
/// T-175: Городские проекты и общественные работы (Gothic / Elex). Город может попросить
/// ресурсы на стену, колодец или мост; вклад даёт влияние, скидки и меняет облик поселения
/// и его защиту. Упрощённо:
/// — CityProjects.Donate(type): вклад ресурсов (стена/колодец/мост);
/// — эффект: влияние + защита/сборы;
/// — счётчики: Donated, byType.
/// </summary>
public static class CityProjects
{
    public enum ProjectType { Wall, Well, Bridge }

    private static int _walls;
    private static int _wells;
    private static int _bridges;
    private static int _influence;

    /// <summary>Стен построено.</summary>
    public static int Walls => _walls;
    /// <summary>Колодцев построено.</summary>
    public static int Wells => _wells;
    /// <summary>Мостов построено.</summary>
    public static int Bridges => _bridges;
    /// <summary>Влияния получено.</summary>
    public static int Influence => _influence;

    /// <summary>T-175: сделать вклад. Возвращает true, если вклад сделан.</summary>
    public static bool Donate(ProjectType type)
    {
        // Требуется ресурс: стена — камень ×3; колодец — дерево ×2; мост — камень ×2
        switch (type)
        {
            case ProjectType.Wall:
                if (Inventory.Get("камень") < 3) { ControlsHint.Notice("🏗️ Проект: нужно 3 камня"); return false; }
                Inventory.Remove("камень", 3);
                _walls++;
                _influence += 10;
                ControlsHint.Notice($"🏗️ Стена построена: влияние {_influence}");
                break;
            case ProjectType.Well:
                if (Inventory.Get("дерево") < 2) { ControlsHint.Notice("🏗️ Проект: нужно 2 дерева"); return false; }
                Inventory.Remove("дерево", 2);
                _wells++;
                _influence += 5;
                ControlsHint.Notice($"🏗️ Колодец построен: влияние {_influence}");
                break;
            case ProjectType.Bridge:
                if (Inventory.Get("камень") < 2) { ControlsHint.Notice("🏗️ Проект: нужно 2 камня"); return false; }
                Inventory.Remove("камень", 2);
                _bridges++;
                _influence += 8;
                ControlsHint.Notice($"🏗️ Мост построен: влияние {_influence}");
                break;
        }

        Debug.Log($"[CityProjects] вклад: {type}, влияние {_influence}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _walls = 0;
        _wells = 0;
        _bridges = 0;
        _influence = 0;
    }
}