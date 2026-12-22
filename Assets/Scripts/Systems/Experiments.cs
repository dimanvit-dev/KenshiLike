using UnityEngine;

/// <summary>
/// T-159: Эксперименты и открытие рецептов (The Long Dark). Неудачные опыты с материалами
/// дают опыт крафта и иногда открывают новые рецепты. Упрощённо:
/// — Experiments.Try(): эксперимент (шанс 20%: новый рецепт открыт; иначе — опыт крафта);
/// — счётчики: Tried, RecipesDiscovered, CraftXp.
/// </summary>
public static class Experiments
{
    private static int _tried;
    private static int _recipesDiscovered;
    private static int _craftXp;

    /// <summary>Опытов проведено.</summary>
    public static int Tried => _tried;
    /// <summary>Рецептов открыто.</summary>
    public static int RecipesDiscovered => _recipesDiscovered;
    /// <summary>Опыта крафта получено.</summary>
    public static int CraftXp => _craftXp;

    /// <summary>T-159: провести эксперимент. Возвращает true, если рецепт открыт.</summary>
    public static bool Try()
    {
        _tried++;

        // Шанс 20%: новый рецепт
        if (Random.value < 0.2f)
        {
            _recipesDiscovered++;
            ControlsHint.Notice($"🧪 Рецепт открыт! (всего {_recipesDiscovered})");
            Debug.Log($"[Experiments] рецепт открыт #{_recipesDiscovered}");
            return true;
        }

        // Иначе: опыт крафта +5
        _craftXp += 5;
        Debug.Log($"[Experiments] опыт крафта +5 (всего {_craftXp})");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _tried = 0;
        _recipesDiscovered = 0;
        _craftXp = 0;
    }
}