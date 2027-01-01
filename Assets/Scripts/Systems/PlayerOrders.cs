using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-348 (HB16): ордера игрока — выставить лот на продажу в городе с ценой и комиссией,
/// NPC скупают по мере спроса, история и отмена. API: PlaceOrder(city, item, count, price),
/// CancelOrder(orderId), GetOrders(city), TickOrders() (вызывается периодически — NPC скупают лоты).
/// Интегрируется с Trader (шанс покупки лота) и SaveSystem (T-350 — сохранение ордеров).
/// </summary>
public static class PlayerOrders
{
    public class Order
    {
        public string id;
        public string city;          // город, где выставлен лот
        public string item;          // предмет на продажу
        public int count;            // количество
        public int price;            // цена за штуку
        public float commission;     // комиссия города (0..0.3)
        public float placedAt;       // Time.time размещения
        public bool completed;       // выполнен ли лот
        public int soldCount;        // сколько продано
    }

    private static readonly List<Order> _orders = new List<Order>();
    private static int _nextId = 1;
    private static int _placedCount;
    private static int _completedCount;

    /// <summary>Сколько ордеров выставлено (для самопроверки).</summary>
    public static int PlacedCount => _placedCount;
    /// <summary>Сколько ордеров выполнено (для самопроверки).</summary>
    public static int CompletedCount => _completedCount;

    /// <summary>Выставить лот на продажу в городе: проверить инвентарь, списать предметы, создать ордер.</summary>
    public static bool PlaceOrder(string city, string item, int count, int pricePerUnit, bool silent = false)
    {
        if (Inventory.Get(item) < count)
        {
            if (!silent) ControlsHint.Notice($"Не хватает {item}: нужно {count}, есть {Inventory.Get(item)}");
            return false;
        }
        if (count <= 0 || pricePerUnit <= 0)
        {
            if (!silent) ControlsHint.Notice("Количество и цена должны быть положительными");
            return false;
        }

        Inventory.Remove(item, count);
        var order = new Order
        {
            id = "po" + _nextId++,
            city = city,
            item = item,
            count = count,
            price = pricePerUnit,
            commission = 0.1f, // базовая комиссия 10% (модифицируется специализацией города, T-349)
            placedAt = Time.time,
            completed = false,
            soldCount = 0
        };
        _orders.Add(order);
        _placedCount++;
        if (!silent) ControlsHint.Notice($"Лот выставлен: {item} ×{count} в {city} по {pricePerUnit} зол./шт. (комиссия {order.commission:P0})");
        Debug.Log($"[PlayerOrders] лот {order.id}: {item} ×{count} в {city}, цена {pricePerUnit}, комиссия {order.commission:P0}");
        return true;
    }

    /// <summary>Отменить ордер: вернуть предметы в инвентарь, пометить ордер отменённым.</summary>
    public static bool CancelOrder(string orderId, bool silent = false)
    {
        var order = _orders.Find(o => o.id == orderId && !o.completed);
        if (order == null)
        {
            if (!silent) ControlsHint.Notice("Ордер не найден или уже выполнен");
            return false;
        }
        // Вернуть продавшуюся часть + нераспроданную
        int refundCount = order.count - order.soldCount;
        if (refundCount > 0) Inventory.Add(order.item, refundCount, false);
        order.completed = true; // помечаем как завершённый (отменённый)
        if (!silent) ControlsHint.Notice($"Ордер отменён: возвращено {refundCount} {order.item}");
        Debug.Log($"[PlayerOrders] ордер {orderId} отменён: возвращено {refundCount}");
        return true;
    }

    /// <summary>Ордера города (не выполненные).</summary>
    public static List<Order> GetOrders(string city)
    {
        return _orders.FindAll(o => o.city == city && !o.completed);
    }

    /// <summary>Все ордера игрока (для сохранения, T-350).</summary>
    public static List<Order> GetAllOrders() => new List<Order>(_orders);

    /// <summary>Тик ордеров: NPC скупают лоты по мере спроса (упрощённо — каждый тик продаётся 1–3 шт., если есть спрос).</summary>
    public static void TickOrders()
    {
        foreach (var order in _orders)
        {
            if (order.completed) continue;
            // Упрощённо: спрос зависит от категории предмета и времени с размещения
            float timeSincePlaced = Time.time - order.placedAt;
            float buyChance = Mathf.Clamp01(0.1f + timeSincePlaced * 0.01f); // шанс растёт со временем
            if (Random.value < buyChance)
            {
                int sellCount = Mathf.Min(order.count - order.soldCount, Random.Range(1, 4));
                if (sellCount <= 0) { order.completed = true; _completedCount++; continue; }

                int revenue = sellCount * order.price;
                int commissionGold = Mathf.RoundToInt(revenue * order.commission);
                int netRevenue = revenue - commissionGold;

                Inventory.Add("золото", netRevenue, false);
                order.soldCount += sellCount;
                if (order.soldCount >= order.count)
                {
                    order.completed = true;
                    _completedCount++;
                }
                Debug.Log($"[PlayerOrders] продано {sellCount} {order.item} в {order.city}: +{netRevenue} зол. (комиссия {commissionGold})");
            }
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _orders.Clear();
        _nextId = 1;
        _placedCount = 0;
        _completedCount = 0;
        Debug.Log("[PlayerOrders] сброшено при новой игре");
    }

    // M40 (HB16, T-350): сохранение активных ордеров
    /// <summary>Снапшот активных ордеров для save.json: запись = id|город|предмет|количество|цена|комиссия|продано|остатокВремени.</summary>
    public static List<SaveStringList> SnapshotActive()
    {
        var result = new List<SaveStringList>();
        foreach (var o in _orders)
        {
            if (o.completed) continue;
            var sl = new SaveStringList();
            sl.values.Add(string.Join("|", o.id, o.city, o.item, o.count, o.price,
                o.commission.ToString("F2"), o.soldCount, Mathf.Max(0f, Time.time - o.placedAt).ToString("F0")));
            result.Add(sl);
        }
        return result;
    }

    /// <summary>Восстановить активные ордера из save.json.</summary>
    public static void RestoreActive(List<SaveStringList> records)
    {
        _orders.Clear();
        if (records == null) return;
        foreach (var sl in records)
        {
            if (sl.values.Count == 0) continue;
            var parts = sl.values[0].Split('|');
            if (parts.Length < 8) continue;
            var order = new Order
            {
                id = parts[0],
                city = parts[1],
                item = parts[2],
                count = int.Parse(parts[3]),
                price = int.Parse(parts[4]),
                commission = float.Parse(parts[5]),
                soldCount = int.Parse(parts[6]),
                placedAt = Time.time - float.Parse(parts[7]),
                completed = false
            };
            _orders.Add(order);
        }
    }
}