using UnityEngine;

/// <summary>
/// T-196: Естественные укрытия: пещеры и навесы (The Long Dark). В скалах и оврагах есть
/// пещеры и навесы, где можно переждать бурю и переночевать; внутри могут быть следы зверей,
/// старые припасы и опасности. Упрощённо:
/// — NaturalShelters.Shelter(): укрытие (шанс 70%: безопасно; иначе — опасность);
/// — счётчики: Used, Dangers.
/// </summary>
public static class NaturalShelters
{
    private static int _used;
    private static int _dangers;
    private static int _suppliesFound;

    /// <summary>Укрытий использовано.</summary>
    public static int Used => _used;
    /// <summary>Опасностей.</summary>
    public static int Dangers => _dangers;
    /// <summary>Припасов найдено.</summary>
    public static int SuppliesFound => _suppliesFound;

    /// <summary>T-196: использовать укрытие. Возвращает true, если безопасно (70%).</summary>
    public static bool Shelter()
    {
        _used++;

        if (Random.value < 0.7f)
        {
            // Припасы: 50%
            if (Random.value < 0.5f)
            {
                _suppliesFound++;
                Inventory.Add("еда", 1, false);
                ControlsHint.Notice("🍖 Припасы найдены в укрытии");
            }
            ControlsHint.Notice("🏠 Укрытие безопасное");
            Debug.Log($"[NaturalShelters] укрытие #{_used}");
            return true;
        }

        _dangers++;
        ControlsHint.Notice("⚠️ Опасность в укрытии!");
        Debug.Log($"[NaturalShelters] опасность #{_dangers}");
        return false;
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _used = 0;
        _dangers = 0;
        _suppliesFound = 0;
    }
}