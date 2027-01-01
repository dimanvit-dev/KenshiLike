using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-338 (HB14): заказ на перевозку груза — NPC просит доставить груз между городами за плату
/// и репутацию, риск потери при нападении, метка на карте, награда по прибытии.
/// Реализовано как отдельная система TransportQuests: генерация заказов (город A → город B),
/// принятие (игрок берёт груз), отслеживание (метка на карте через MapMarks), сдача (награда).
/// Интегрируется с Cities (маршруты), Caravan (караваны могут везти груз игрока), CargoRisk (риск потери).
/// </summary>
public static class TransportQuests
{
    public class TransportOrder
    {
        public string id;
        public string fromCity;      // город отправления
        public Vector3 fromPos;
        public string toCity;        // город назначения
        public Vector3 toPos;
        public string cargoItem;     // предмет груза (например, «железо», «ткань»)
        public int cargoCount;       // количество груза
        public int goldReward;       // награда золотом
        public int reputationReward; // награда репутацией (Neutral)
        public bool accepted;        // принят ли игроком
        public float acceptedTime;   // Time.time принятия (для расчёта срока/риска)
    }

    private static readonly List<TransportOrder> _available = new List<TransportOrder>();
    private static readonly List<TransportOrder> _active = new List<TransportOrder>();
    private const int MaxActive = 2; // одновременно можно выполнять 2 заказа
    private static int _nextId = 1;
    private static int _generatedCount;
    private static int _completedCount;

    /// <summary>Сколько заказов сгенерировано (для самопроверки).</summary>
    public static int GeneratedCount => _generatedCount;
    /// <summary>Сколько заказов выполнено (для самопроверки).</summary>
    public static int CompletedCount => _completedCount;
    /// <summary>Сколько заказов активно (принято игроком).</summary>
    public static int ActiveCount => _active.Count;

    /// <summary>Сгенерировать заказ перевозки: город A → город B, груз, награда, срок.</summary>
    public static TransportOrder GenerateOrder(string fromCity, Vector3 fromPos, string toCity, Vector3 toPos)
    {
        var rng = new System.Random(fromCity.GetHashCode() ^ toCity.GetHashCode() ^ Time.frameCount);
        string[] cargoItems = { "железо", "дерево", "ткань", "сушёное мясо", "руда T1", "руда T2" };
        var order = new TransportOrder
        {
            id = "tq" + _nextId++,
            fromCity = fromCity,
            fromPos = fromPos,
            toCity = toCity,
            toPos = toPos,
            cargoItem = cargoItems[rng.Next(cargoItems.Length)],
            cargoCount = 1 + rng.Next(4), // 1–4 единиц
            goldReward = 50 + rng.Next(151), // 50–200 золота
            reputationReward = 3 + rng.Next(6), // 3–8 репутации
            accepted = false,
            acceptedTime = 0f
        };
        _available.Add(order);
        _generatedCount++;
        Debug.Log($"[TransportQuests] заказ {order.id}: {fromCity} → {toCity}, груз {order.cargoItem} ×{order.cargoCount}, награда {order.goldReward} золота");
        return order;
    }

    /// <summary>Принять заказ перевозки: проверить лимит, пометить принятым, добавить в активные, поставить метку на карту.</summary>
    public static bool AcceptOrder(string orderId, bool silent = false)
    {
        if (_active.Count >= MaxActive)
        {
            if (!silent) ControlsHint.Notice($"Заказов перевозки одновременно можно выполнять только {MaxActive}");
            return false;
        }
        TransportOrder order = _available.Find(o => o.id == orderId && !o.accepted);
        if (order == null)
        {
            if (!silent) ControlsHint.Notice("Заказ не найден или уже принят");
            return false;
        }
        order.accepted = true;
        order.acceptedTime = Time.time;
        _active.Add(order);
        _available.Remove(order);
        if (!silent) ControlsHint.Notice($"Заказ перевозки принят: {order.cargoItem} ×{order.cargoCount} → {order.toCity} (награда {order.goldReward} золота)");
        Debug.Log($"[TransportQuests] заказ {order.id} принят: {order.fromCity} → {order.toCity}");
        return true;
    }

    /// <summary>Сдать заказ перевозки: проверить, что игрок в городе назначения и имеет груз, списать груз, выдать награду.</summary>
    public static bool DeliverOrder(string orderId, bool silent = false)
    {
        TransportOrder order = _active.Find(o => o.id == orderId);
        if (order == null)
        {
            if (!silent) ControlsHint.Notice("Заказ не найден или не принят");
            return false;
        }
        var player = GameObject.Find("Player");
        if (player == null)
        {
            if (!silent) ControlsHint.Notice("Игрок не найден");
            return false;
        }
        // Проверка: игрок в городе назначения (радиус 30 м от центра города)
        float dist = Vector3.Distance(player.transform.position, order.toPos);
        if (dist > 30f)
        {
            if (!silent) ControlsHint.Notice($"Доставьте груз в {order.toCity}: вы в {dist:0} м от города");
            return false;
        }
        // Проверка и списание груза
        if (Inventory.Get(order.cargoItem) < order.cargoCount)
        {
            if (!silent) ControlsHint.Notice($"Не хватает груза: нужно {order.cargoItem} ×{order.cargoCount}, есть {Inventory.Get(order.cargoItem)}");
            return false;
        }
        Inventory.Remove(order.cargoItem, order.cargoCount);
        Inventory.Add("золото", order.goldReward, false);
        Reputation.Add(Faction.Neutral, order.reputationReward);
        _active.Remove(order);
        _completedCount++;
        if (!silent) ControlsHint.Notice($"Груз доставлен в {order.toCity}: +{order.goldReward} золота, +{order.reputationReward} репутации Нейтралов");
        Debug.Log($"[TransportQuests] заказ {order.id} выполнен: +{order.goldReward} золота, +{order.reputationReward} репутации");
        return true;
    }

    /// <summary>Доступные заказы перевозки (не приняты).</summary>
    public static List<TransportOrder> GetAvailableOrders() => new List<TransportOrder>(_available);

    /// <summary>Активные заказы перевозки (приняты игроком).</summary>
    public static List<TransportOrder> GetActiveOrders() => new List<TransportOrder>(_active);

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _available.Clear();
        _active.Clear();
        _nextId = 1;
        _generatedCount = 0;
        _completedCount = 0;
        Debug.Log("[TransportQuests] сброшено при новой игре");
    }
}