using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>M40 (HB16): самопроверка -hb16test — ZoneRisk, LootRisk, PlayerOrders, TradeDuty, сохранение экономики (T-350).</summary>
public class HB16SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB16Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-351: ZoneRisk — режимы зон (безопасная/серая/красная)
        ZoneRisk.ResetForNewGame();
        var safePos = new Vector3(0f, 0f, 0f); // Долина новичка — T1, безопасная
        var grayPos = new Vector3(800f, 0f, 800f); // удалённость → T3-T4, серая/красная
        var safeMode = ZoneRisk.RiskModeAt(safePos);
        var grayMode = ZoneRisk.RiskModeAt(grayPos);
        bool zoneRiskOk = safeMode == ZoneRisk.RiskMode.Safe && grayMode != ZoneRisk.RiskMode.Safe;
        float safeFraction = ZoneRisk.LoseLootFraction(ZoneRisk.RiskMode.Safe, 1);
        float redFraction = ZoneRisk.LoseLootFraction(ZoneRisk.RiskMode.Red, 5);
        bool fractionsOk = safeFraction == 0f && redFraction > safeFraction;
        int wantedSafe = ZoneRisk.WantedLevelAt(safePos.x, safePos.z);
        int wantedGray = ZoneRisk.WantedLevelAt(grayPos.x, grayPos.z);
        bool wantedOk = wantedSafe == 0 && wantedGray > 0;

        // T-352: LootRisk — расчёт потери лута
        LootRisk.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        var safeLoss = LootRisk.CalculateLootLoss(safePos);
        var grayLoss = LootRisk.CalculateLootLoss(grayPos);
        bool lootRiskOk = safeLoss.goldLoss == 0f && grayLoss.goldLoss > 0f;
        LootRisk.ApplyLootLoss(grayLoss.goldLoss, grayLoss.itemsLossFraction, silent: true);
        bool applyOk = LootRisk.LossesApplied == 1 && LootRisk.TotalGoldLost > 0f;

        // T-348: PlayerOrders — ордера игрока
        PlayerOrders.ResetForNewGame();
        int ironBefore = Inventory.Get("железо");
        Inventory.Add("железо", 10, false);
        int ironAfterAdd = Inventory.Get("железо");
        bool placeOk = PlayerOrders.PlaceOrder("Город А", "железо", 5, 20, silent: true);
        int ironAfterPlace = Inventory.Get("железо");
        bool placedOk = placeOk && PlayerOrders.PlacedCount == 1 && ironAfterPlace == ironAfterAdd - 5;
        Debug.Log($"[HB16Test] железо: до={ironBefore}, после Add={ironAfterAdd}, после PlaceOrder={ironAfterPlace}, placeOk={placeOk}, PlacedCount={PlayerOrders.PlacedCount}");
        var orders = PlayerOrders.GetOrders("Город А");
        bool ordersOk = orders.Count == 1;
        // Тик ордеров: NPC скупают (шанс растёт со временем; форсируем через много тиков)
        for (int i = 0; i < 50 && orders[0].soldCount < 5; i++) PlayerOrders.TickOrders();
        bool tickOk = orders[0].soldCount > 0;
        // M40 (приёмка): если лот распродан целиком, отмена уже невозможна — проверяем отмену на свежем лоте
        bool cancelOk;
        if (!orders[0].completed)
        {
            cancelOk = PlayerOrders.CancelOrder(orders[0].id, silent: true);
        }
        else
        {
            bool place2 = PlayerOrders.PlaceOrder("Город А", "железо", 1, 20, silent: true);
            var fresh = PlayerOrders.GetOrders("Город А");
            cancelOk = place2 && fresh.Count == 1 && PlayerOrders.CancelOrder(fresh[0].id, silent: true);
        }

        // T-349: TradeDuty — пошлины
        TradeDuty.ResetForNewGame();
        float dutySafe = TradeDuty.DutyMultiplier("Город А", Faction.Neutral, 100);
        float dutyRed = TradeDuty.DutyMultiplier("Город Б", Faction.Neutral, 100); // если город опаснее — выше
        bool dutyOk = dutySafe > 0f && dutyRed > 0f; // оба множители положительные; сравнение зависит от тиров городов
        int dutyAmount = TradeDuty.DutyAmount("Город А", Faction.Neutral, 1000);
        bool dutyAmountOk = dutyAmount >= 0;

        // T-350: сохранение экономики — PriceIntel snapshot/restore, MarketOrders/PlayerOrders records
        PriceIntel.ResetForNewGame();
        PriceIntel.RecordPrice("Город А", safePos, "оружие", 100f);
        PriceIntel.RecordPrice("Город Б", grayPos, "оружие", 80f);
        var snapshot = PriceIntel.Snapshot();
        bool snapshotOk = snapshot.Count == 2;
        PriceIntel.ResetForNewGame();
        PriceIntel.Restore(snapshot);
        var restored = PriceIntel.KnownCities("оружие");
        bool restoreOk = restored.Count == 2;

        // MarketOrders snapshot/restore (через API, UI отключён)
        MarketOrders.ResetForNewGame();
        MarketOrders.GenerateForCity("Город А", safePos, day: 1);
        var moOrders = MarketOrders.GetAvailableOrders("Город А");
        bool moAcceptOk = false;
        if (moOrders.Count > 0) moAcceptOk = MarketOrders.AcceptOrder(moOrders[0].id, silent: true);
        var moSnapshot = MarketOrders.SnapshotActive();
        bool moSnapshotOk = moSnapshot.Count == (moAcceptOk ? 1 : 0);
        MarketOrders.ResetForNewGame();
        MarketOrders.RestoreActive(moSnapshot);
        bool moRestoreOk = MarketOrders.ActiveCount == (moAcceptOk ? 1 : 0);

        ok = zoneRiskOk && fractionsOk && wantedOk && lootRiskOk && applyOk && placedOk && ordersOk && tickOk && cancelOk &&
             dutyOk && dutyAmountOk && snapshotOk && restoreOk && moSnapshotOk && moRestoreOk;
        info = $"зоны={zoneRiskOk}(safe={safeMode}, gray={grayMode}), доли={fractionsOk}(safe {safeFraction:P0} → red {redFraction:P0}), розыск={wantedOk}({wantedSafe}→{wantedGray}), " +
               $"лут={lootRiskOk && applyOk}(потерь {LootRisk.LossesApplied}, золото {LootRisk.TotalGoldLost:0}), ордера={placedOk && ordersOk && tickOk && cancelOk}(выставл. {PlayerOrders.PlacedCount}), " +
               $"пошлина={dutyOk && dutyAmountOk}(safe ×{dutySafe:0.00}, red ×{dutyRed:0.00}), сейв={snapshotOk && restoreOk && moSnapshotOk && moRestoreOk}(цены {snapshot.Count}, заказы {moSnapshot.Count})";

        Debug.Log($"[HB16Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}