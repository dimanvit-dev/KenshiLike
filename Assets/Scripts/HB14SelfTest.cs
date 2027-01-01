using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>M40 (HB14): самопроверка -hb14test — CityEconomy, MarketOrders, Stables, SaveSystem (маунт/груз), TransportQuests.</summary>
public class HB14SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB14Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-341: CityEconomy — специализация городов, множители цен
        CityEconomy.ResetForNewGame();
        var city1 = new Vector3(100f, 0f, 200f);
        var city2 = new Vector3(-300f, 0f, 150f);
        var industries1 = CityEconomy.Industries("Город А", city1);
        var industries2 = CityEconomy.Industries("Город Б", city2);
        bool industriesOk = industries1.Count >= 2 && industries1.Count <= 3 && industries2.Count >= 2 && industries2.Count <= 3;
        // Детерминированность: повторный вызов даёт тот же результат
        var industries1Again = CityEconomy.Industries("Город А", city1);
        bool deterministicOk = industries1.Count == industries1Again.Count;
        // Множители цен: специализация → дешевле покупка/дороже продажа
        string testCategory = industries1.Count > 0 ? industries1[0] : "еда";
        float buyMul = CityEconomy.BuyMul("Город А", city1, testCategory);
        float sellMul = CityEconomy.SellMul("Город А", city1, testCategory);
        bool priceOk = buyMul <= 0.75f && sellMul >= 1.25f; // специализированная категория

        // T-342: MarketOrders — доска заказов города
        MarketOrders.ResetForNewGame();
        MarketOrders.GenerateForCity("Город А", city1, day: 1);
        bool generatedOk = MarketOrders.GeneratedCount >= 1;
        var orders = MarketOrders.GetAvailableOrders("Город А");
        bool ordersOk = orders.Count >= 1;
        // Принять и сдать заказ (упрощённо: добавляем предмет в инвентарь и сдаём)
        bool acceptOk = false, deliverOk = false;
        if (orders.Count > 0)
        {
            var order = orders[0];
            acceptOk = MarketOrders.AcceptOrder(order.id, silent: true);
            Inventory.Add(order.item, order.count, false);
            deliverOk = MarketOrders.DeliverOrder(order.id, silent: true);
        }
        bool marketOk = generatedOk && ordersOk && acceptOk && deliverOk && MarketOrders.CompletedCount == 1;

        // T-339: Stables — покупка/постой/кормление/лечение маунта
        Stables.ResetForNewGame();
        MountCarry.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        bool buyOk = Stables.BuyMount(2, silent: true) && Stables.BoughtCount == 1 && MountCarry.Tier == 2;
        bool restOk = Stables.RestMount(silent: true) && Stables.RestedCount == 1;
        Inventory.Add("сушёное мясо", 3, false);
        bool feedOk = Stables.FeedMount(silent: true) && Stables.FedCount == 1;
        bool healOk = Stables.HealMount(silent: true) && Stables.HealedCount == 1;
        bool stablesOk = buyOk && restOk && feedOk && healOk;

        // T-340: сохранение маунта/груза/повозки — сохраняем в слот 1, загружаем, проверяем
        SaveSystem.SaveTo(1);
        MountCarry.ResetForNewGame();
        MountTiers.ResetForNewGame();
        WagonTransport.ResetForNewGame();
        WagonTransport.AcquireWagon(silent: true);
        WagonTransport.Load(50f, silent: true);
        SaveSystem.SaveTo(1); // перезаписываем с повозкой
        MountCarry.ResetForNewGame();
        MountTiers.ResetForNewGame();
        WagonTransport.ResetForNewGame();
        bool loaded = SaveSystem.LoadFrom(1);
        bool saveOk = loaded && MountCarry.HasMount && MountCarry.Tier >= 1;
        try { string p1 = SaveSystem.PathFor(1); if (System.IO.File.Exists(p1)) System.IO.File.Delete(p1); } catch { }

        // T-338: TransportQuests — заказ на перевозку груза
        TransportQuests.ResetForNewGame();
        var fromCity = new Vector3(50f, 0f, 50f);
        var toCity = new Vector3(-100f, 0f, -150f);
        var tqOrder = TransportQuests.GenerateOrder("Город А", fromCity, "Город Б", toCity);
        bool tqGenerated = tqOrder != null && TransportQuests.GeneratedCount == 1;
        bool tqAccept = TransportQuests.AcceptOrder(tqOrder.id, silent: true);
        // Упрощённо: добавляем груз и телепортируем игрока в город назначения для сдачи
        Inventory.Add(tqOrder.cargoItem, tqOrder.cargoCount, false);
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.transform.position = toCity + Vector3.up * 2f;
        yield return new WaitForSeconds(0.5f); // даём кадр на обновление позиции
        bool tqDeliver = TransportQuests.DeliverOrder(tqOrder.id, silent: true);
        if (cc != null) cc.enabled = true;
        bool transportOk = tqGenerated && tqAccept && tqDeliver && TransportQuests.CompletedCount == 1;

        ok = industriesOk && deterministicOk && priceOk && marketOk && stablesOk && saveOk && transportOk;
        info = $"города={industriesOk}(отраслей {industries1.Count}), детерминиров={deterministicOk}, цены={priceOk}(покупка {buyMul:0.00}, продажа {sellMul:0.00}), " +
               $"заказы={marketOk}(сгенер. {MarketOrders.GeneratedCount}, выполн. {MarketOrders.CompletedCount}), стойла={stablesOk}(куп/отдых/корм/леч), " +
               $"сейв={saveOk}(маунт T{MountCarry.Tier}), перевозка={transportOk}(выполн. {TransportQuests.CompletedCount})";

        Debug.Log($"[HB14Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}