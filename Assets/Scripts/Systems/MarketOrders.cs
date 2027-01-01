using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-342 (HB14): доска заказов города — NPC-заказы «принеси N ресурсов/предметов» с наградой,
/// сроком, репутацией и ограничением одновременных. Генерация, принятие, сдача; API и тест.
/// Заказы детерминированы от города/дня; принятые заказы хранятся в MarketOrders.Active;
/// сдача — проверка инвентаря, награда (золото/репутация), удаление из активных.
/// </summary>
public static class MarketOrders
{
    public class Order
    {
        public string id;
        public string city;          // город-заказчик
        public string item;          // требуемый предмет
        public int count;            // количество
        public int goldReward;       // награда золотом
        public int reputationReward; // награда репутацией (фракция Neutral)
        public float deadline;       // Time.time + срок (секунды)
        public bool accepted;        // принят ли игроком
    }

    private static readonly List<Order> _available = new List<Order>();   // доступные заказы (не приняты)
    private static readonly List<Order> _active = new List<Order>();     // принятые игроком заказы
    private const int MaxActive = 3;                                      // ограничение одновременных
    private static int _nextId = 1;
    private static int _generatedCount;
    private static int _completedCount;

    /// <summary>Сколько заказов сгенерировано (для самопроверки).</summary>
    public static int GeneratedCount => _generatedCount;
    /// <summary>Сколько заказов выполнено (для самопроверки).</summary>
    public static int CompletedCount => _completedCount;
    /// <summary>Сколько заказов активно (принято игроком).</summary>
    public static int ActiveCount => _active.Count;

    /// <summary>Сгенерировать заказы для города: 1–3 заказа, детерминировано от города/дня.</summary>
    public static void GenerateForCity(string cityName, Vector3 cityPos, int day)
    {
        int seed = cityName.GetHashCode() ^ day;
        var rng = new System.Random(seed);
        int count = 1 + rng.Next(3); // 1–3 заказа
        string[] items = { "железо", "дерево", "ткань", "сушёное мясо", "хлеб", "целебное зелье", "руда T1", "руда T2" };

        for (int i = 0; i < count; i++)
        {
            var order = new Order
            {
                id = "mo" + _nextId++,
                city = cityName,
                item = items[rng.Next(items.Length)],
                count = 1 + rng.Next(5), // 1–5 единиц
                goldReward = 20 + rng.Next(81), // 20–100 золота
                reputationReward = 1 + rng.Next(4), // 1–4 репутации
                deadline = Time.time + 300f + rng.Next(601), // 300–900 секунд срок
                accepted = false
            };
            _available.Add(order);
            _generatedCount++;
        }
        Debug.Log($"[MarketOrders] {cityName}: сгенерировано {count} заказов (день {day})");
    }

    /// <summary>Принять заказ: проверить лимит одновременных, пометить принятым, добавить в активные.</summary>
    public static bool AcceptOrder(string orderId, bool silent = false)
    {
        if (_active.Count >= MaxActive)
        {
            if (!silent) ControlsHint.Notice($"Доска заказов: одновременно можно выполнять только {MaxActive} заказа");
            return false;
        }
        Order order = _available.Find(o => o.id == orderId && !o.accepted);
        if (order == null)
        {
            if (!silent) ControlsHint.Notice("Заказ не найден или уже принят");
            return false;
        }
        order.accepted = true;
        _active.Add(order);
        _available.Remove(order);
        if (!silent) ControlsHint.Notice($"Заказ принят: {order.item} ×{order.count} для {order.city} (награда {order.goldReward} золота, срок {order.deadline - Time.time:0} с)");
        Debug.Log($"[MarketOrders] заказ {order.id} принят: {order.item} ×{order.count}");
        return true;
    }

    /// <summary>Сдать заказ: проверить инвентарь, списать предметы, выдать награду, удалить из активных.</summary>
    public static bool DeliverOrder(string orderId, bool silent = false)
    {
        Order order = _active.Find(o => o.id == orderId);
        if (order == null)
        {
            if (!silent) ControlsHint.Notice("Заказ не найден или не принят");
            return false;
        }
        if (Time.time > order.deadline)
        {
            if (!silent) ControlsHint.Notice("Срок заказа истёк");
            _active.Remove(order);
            return false;
        }
        if (Inventory.Get(order.item) < order.count)
        {
            if (!silent) ControlsHint.Notice($"Не хватает {order.item}: нужно {order.count}, есть {Inventory.Get(order.item)}");
            return false;
        }
        Inventory.Remove(order.item, order.count);
        Inventory.Add("золото", order.goldReward, false);
        Reputation.Add(Faction.Neutral, order.reputationReward);
        _active.Remove(order);
        _completedCount++;
        if (!silent) ControlsHint.Notice($"Заказ выполнен: +{order.goldReward} золота, +{order.reputationReward} репутации Нейтралов");
        Debug.Log($"[MarketOrders] заказ {order.id} выполнен: +{order.goldReward} золота, +{order.reputationReward} репутации");
        return true;
    }

    /// <summary>Доступные заказы города (не приняты).</summary>
    public static List<Order> GetAvailableOrders(string cityName)
    {
        return _available.FindAll(o => o.city == cityName && !o.accepted);
    }

    /// <summary>Активные заказы игрока (приняты, не сданы).</summary>
    public static List<Order> GetActiveOrders() => new List<Order>(_active);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _available.Clear();
        _active.Clear();
        _nextId = 1;
        _generatedCount = 0;
        _completedCount = 0;
        Debug.Log("[MarketOrders] сброшено при новой игре");
    }

    // M40 (HB16, T-350): сохранение активных заказов
    /// <summary>Снапшот активных заказов для save.json: запись = id|город|предмет|количество|наградаЗолото|репутация|остатокСрока.</summary>
    public static List<SaveStringList> SnapshotActive()
    {
        var result = new List<SaveStringList>();
        foreach (var o in _active)
        {
            var sl = new SaveStringList();
            sl.values.Add(string.Join("|", o.id, o.city, o.item, o.count, o.goldReward, o.reputationReward,
                Mathf.Max(0f, o.deadline - Time.time).ToString("F0")));
            result.Add(sl);
        }
        return result;
    }

    /// <summary>Восстановить активные заказы из save.json (срок отсчитывается заново от Time.time).</summary>
    public static void RestoreActive(List<SaveStringList> records)
    {
        _active.Clear();
        if (records == null) return;
        foreach (var sl in records)
        {
            if (sl.values.Count == 0) continue;
            var parts = sl.values[0].Split('|');
            if (parts.Length < 7) continue;
            var order = new Order
            {
                id = parts[0],
                city = parts[1],
                item = parts[2],
                count = int.Parse(parts[3]),
                goldReward = int.Parse(parts[4]),
                reputationReward = int.Parse(parts[5]),
                deadline = Time.time + float.Parse(parts[6]),
                accepted = true
            };
            _active.Add(order);
        }
    }
}