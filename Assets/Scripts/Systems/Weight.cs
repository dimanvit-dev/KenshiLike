using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-049: Вес и объём рюкзака (Project Zomboid). Предметы имеют вес и объём; перегруз
/// замедляет, нужны сумки, повозки или сброс хлама. Упрощённо: каждый предмет имеет вес
/// (1–3 кг); лимит 30 кг; перегруз → замедление (множитель 1 − (Вес/Лимит − 1) × 0.5).
/// </summary>
public static class Weight
{
    private const float Capacity = 30f; // лимит веса 30 кг
public static float ExtraCapacity { get; set; } // T-335: бонус грузоподъёмности маунта/повозки

    private static readonly Dictionary<string, float> _itemWeights = new Dictionary<string, float>
    {
        { "еда", 1f },
        { "бинт", 0.5f },
        { "железо", 2f },
        { "ткань", 0.8f },
        { "шкура волка", 1.5f },
        { "кожа", 1f },
        { "железная пластина", 3f },
        { "золото", 0.1f },
        { "аномальный кристалл", 0.5f },
        { "дикий гриб", 0.3f },
        { "осколок стекла", 0.2f },
        { "соляной кристалл", 0.4f }
    };

    /// <summary>Текущий вес инвентаря (кг).</summary>
    public static float CurrentWeight
    {
        get
        {
            float total = 0f;
            foreach (var kvp in _itemWeights)
            {
                int count = Inventory.Get(kvp.Key);
                total += count * kvp.Value;
            }
            return total;
        }
    }

    /// <summary>Лимит веса (кг).</summary>
    public static float Limit => Capacity + ExtraCapacity;

    /// <summary>Перегруз? (Вес > Лимита)</summary>
    public static bool OverEncumbered => CurrentWeight > Limit;

    /// <summary>Множитель скорости от перегруза: 1.0 (нет перегруза) → 0.5 (двойной перегруз).</summary>
    public static float SpeedMultiplier
    {
        get
        {
            float w = CurrentWeight;
            float cap = Mathf.Max(1f, Capacity + ExtraCapacity);
            if (w <= cap) return 1f;
            // Перегруз: замедление 1 − (Вес/Лимит − 1) × 0.5, минимум 0.5
            float overFactor = (w / cap) - 1f;
            return Mathf.Max(0.5f, 1f - overFactor * 0.5f);
        }
    }

    /// <summary>Сброс при новой игре (статических данных нет — заглушка).</summary>
    public static void ResetForNewGame() { ExtraCapacity = 0f; }
}