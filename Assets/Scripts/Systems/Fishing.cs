using UnityEngine;

/// <summary>
/// T-152: Рыбалка и готовка улова (The Long Dark). У прудов и рек можно ловить рыбу
/// удочкой или сетью; улов готовится на костре, но требует времени. Упрощённо:
/// — Fishing.Catch(): поймать рыбу (шанс 40%: +1 рыба);
/// — Cooking.Cook(): приготовить на костре (тратит время, +сытость);
/// — счётчики: Caught, Cooked.
/// </summary>
public static class Fishing
{
    private static int _caught;

    /// <summary>Поймано рыбы.</summary>
    public static int Caught => _caught;

    /// <summary>T-152: поймать рыбу. Возвращает true, если поймано.</summary>
    public static bool Catch()
    {
        if (Random.value < 0.4f)
        {
            _caught++;
            Inventory.Add("рыба", 1, false);
            ControlsHint.Notice($"🐟 Поймана рыба (всего {_caught})");
            Debug.Log($"[Fishing] поймано #{_caught}");
            return true;
        }
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _caught = 0;
    }
}

/// <summary>Готовка улова.</summary>
public static class Cooking
{
    private static int _cooked;

    /// <summary>Приготовлено.</summary>
    public static int Cooked => _cooked;

    /// <summary>T-152: приготовить рыбу на костре. Возвращает true, если есть рыба.</summary>
    public static bool Cook()
    {
        if (Inventory.Get("рыба") < 1) { ControlsHint.Notice("🍳 Готовка: нет рыбы"); return false; }

        Inventory.Remove("рыба", 1);
        Inventory.Add("жареная рыба", 1, false);
        _cooked++;
        ControlsHint.Notice($"🍳 Рыба приготовлена (всего {_cooked})");
        Debug.Log($"[Cooking] приготовлено #{_cooked}");
        return true;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _cooked = 0;
    }
}