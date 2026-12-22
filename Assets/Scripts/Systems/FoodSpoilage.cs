using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-094: Порча продуктов (The Long Dark). Еда портится со временем: хлеб — 5 минут,
/// сушёное мясо — 15 минут (консерва). Упрощённо:
/// — FIFO-очередь на продукт: при Inventory.Add запоминаем время acquisition;
/// — Tick: если продукт лежит дольше срока — 1 единица портится (списывается из
///   инвентаря, счётчик Spoiled++, уведомление);
/// — запас в дальнюю дорогу: Journey-вехи дают подсказку «возьми сушёное мясо»
///   (сушёное мясо живёт дольше — единственный запас на дорогу).
/// </summary>
public static class FoodSpoilage
{
    /// <summary>Срок жизни продукта (секунд).</summary>
    private static float ShelfLifeOf(string item)
    {
        if (item == Hunger.Bread) return 300f;        // хлеб — 5 минут
        if (item == Hunger.DriedMeat) return 900f;    // сушёное мясо — 15 минут (консерва)
        return float.PositiveInfinity;                  // прочее не портится
    }

    private static readonly Dictionary<string, List<float>> _acquired = new Dictionary<string, List<float>>();
    private static int _spoiled;

    /// <summary>Сколько единиц еды испортилось за сессию.</summary>
    public static int Spoiled => _spoiled;

    /// <summary>T-094: продукт приобретён — запоминаем время (вызывается из Inventory.Add).</summary>
    public static void NoteAcquired(string item, int count)
    {
        if (string.IsNullOrEmpty(item) || count <= 0) return;
        if (!float.IsPositiveInfinity(ShelfLifeOf(item)))
        {
            if (!_acquired.TryGetValue(item, out var list))
            {
                list = new List<float>();
                _acquired[item] = list;
            }
            for (int i = 0; i < count; i++) list.Add(Time.time);
        }
    }

    /// <summary>Вызывается каждый кадр из FoodSpoilageDriver.</summary>
    public static void Tick()
    {
        foreach (var kv in _acquired)
        {
            var list = kv.Value;
            float life = ShelfLifeOf(kv.Key);
            while (list.Count > 0 && Time.time - list[0] > life)
            {
                list.RemoveAt(0);
                _spoiled++;
                // Списываем испортившуюся единицу из инвентаря
                Inventory.Remove(kv.Key, 1);
                ControlsHint.Notice($"🤢 {kv.Key} испортился");
                Debug.Log($"[FoodSpoilage] {kv.Key} испортился (срок {life:0} с), всего={_spoiled}");
            }
        }
    }

    /// <summary>T-094: сколько единиц продукта в очереди acquisitions (для теста).</summary>
    public static int QueueCountOf(string item)
    {
        return _acquired.TryGetValue(item, out var list) ? list.Count : 0;
    }

    /// <summary>T-094: форсировать порчу (для теста -spoiltest): положить хлеб «давным-давно».</summary>
    public static void ForceSpoil(string item)
    {
        float life = ShelfLifeOf(item);
        if (float.IsPositiveInfinity(life)) return; // не портится — нечего форсировать
        if (!_acquired.TryGetValue(item, out var list))
        {
            list = new List<float>();
            _acquired[item] = list;
        }
        list.Add(Time.time - life - 1f); // время «до срока»
        list.Sort();                       // форсированная запись должна быть в начале (самая старая)
        Debug.Log($"[FoodSpoilage][diag] ForceSpoil({item}): очередь={list.Count}, peek={list[0]:0}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _acquired.Clear();
        _spoiled = 0;
    }
}

/// <summary>Драйвер порчи продуктов.</summary>
public class FoodSpoilageDriver : MonoBehaviour
{
    private void Update() => FoodSpoilage.Tick();
}