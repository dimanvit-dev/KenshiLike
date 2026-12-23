using UnityEngine;

/// <summary>
/// T-168: Торговая фактория-форпост (Gothic / Elex). В диком краю основывается фактория
/// с производством, складом и гарнизоном; она приносит доход и ресурсы, но требует
/// защиты от рейдов и снабжения. Упрощённо:
/// — Factory.Build(): построить факторию (тратит ресурсы: дерево/камень);
/// — доход: золото + ресурсы (счётчик);
/// — счётчики: Built, Income, Raids.
/// </summary>
public static class Factory
{
    private static int _built;
    private static int _income;
    private static int _raids;

    /// <summary>Построено факторий.</summary>
    public static int Built => _built;
    /// <summary>Дохода получено.</summary>
    public static int Income => _income;
    /// <summary>Набегов пережито.</summary>
    public static int Raids => _raids;

    /// <summary>T-168: построить факторию. Возвращает true, если построено.</summary>
    public static bool Build()
    {
        // Требуется дерево ×3 и камень ×2
        if (Inventory.Get("дерево") < 3) { ControlsHint.Notice("🏭 Фактория: нужно 3 дерева"); return false; }
        if (Inventory.Get("камень") < 2) { ControlsHint.Notice("🏭 Фактория: нужно 2 камня"); return false; }

        Inventory.Remove("дерево", 3);
        Inventory.Remove("камень", 2);
        _built++;
        ControlsHint.Notice("🏭 Фактория построена: производство и склад");
        Debug.Log($"[Factory] фактория #{_built}");
        return true;
    }

    /// <summary>T-168: получить доход.</summary>
    public static void ReceiveIncome()
    {
        int gold = Random.Range(15, 40);
        Inventory.Add("золото", gold, false);
        _income += gold;
        Debug.Log($"[Factory] доход: +{gold} золота (всего {_income})");
    }

    /// <summary>T-168: набег на факторию (шанс 25%).</summary>
    public static void NoteRaid()
    {
        if (_built > 0 && Random.value < 0.25f)
        {
            _raids++;
            ControlsHint.Notice("⚔️ Набег на факторию!");
            Debug.Log($"[Factory] набег #{_raids}");
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _built = 0;
        _income = 0;
        _raids = 0;
    }
}