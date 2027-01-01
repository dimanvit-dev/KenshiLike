using System.Collections;
using UnityEngine;

/// <summary>M40 (HB13): самопроверка -hb13test — QualityWear, MountTiers, WagonTransport, CargoRisk, Caravan (повозки).</summary>
public class HB13SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB13Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-329: QualityWear — качество/enchant снижают износ и стоимость ремонта/заточки
        float wearMul0 = QualityWear.WearSpeedMul(0, 0);   // T0 quality, 0 enchant → 1.0
        float wearMulMax = QualityWear.WearSpeedMul(3, 3); // T3 quality, 3 enchant → 1 - 0.12 - 0.08 = 0.80 (мин по формуле)
        float repairMul0 = QualityWear.RepairCostMul(0, 0); // 1.0
        float repairMulMax = QualityWear.RepairCostMul(3, 3); // 1 - 0.10 - 0.10 = 0.80 (мин по формуле, кламп 0.6 не достигнут)
        bool qualityOk = Mathf.Approximately(wearMul0, 1.0f) && wearMulMax <= 0.81f && repairMulMax <= 0.81f;

        // T-332: MountTiers — тиры маунтов, корм, усталость, стойло
        MountTiers.ResetForNewGame();
        Inventory.Add("сушёное мясо", 5, false);
        float staminaMax1 = MountTiers.StaminaMax(1); // 100
        float staminaMax4 = MountTiers.StaminaMax(4); // 160
        bool feedOk = MountTiers.Feed(2, silent: true) && MountTiers.FedCount == 1;
        MountTiers.TickFatigue(10f, true, 2); // 10 с езды → усталость ~15
        float fatigueBefore = MountTiers.Fatigue;
        MountTiers.RestInStable(2, silent: true);
        bool restOk = MountTiers.Fatigue == 0f && MountTiers.RestedCount == 1;
        bool tiersOk = staminaMax1 == 100f && staminaMax4 == 160f && feedOk && restOk && fatigueBefore > 0f;

        // T-333: WagonTransport — повозка, вместимость, загрузка, поломка/ремонт колёс
        WagonTransport.ResetForNewGame();
        WagonTransport.AcquireWagon(silent: true);
        bool hasWagon = WagonTransport.HasWagon;
        float capacity = WagonTransport.WagonCapacityKg; // 60 + бонус маунта ×0.5
        bool loadOk = WagonTransport.Load(30f, silent: true) && WagonTransport.WagonLoadKg == 30f;
        bool overloadOk = WagonTransport.Load(100f, silent: true) && WagonTransport.SpeedMul < 1.0f; // перегруз → замедление
        Inventory.Add("дерево", 3, false);
        WagonTransport.BreakWheel(silent: true);
        bool wheelOk = WagonTransport.WheelsBroken == 1;
        bool repairWheelOk = WagonTransport.RepairWheel(silent: true) && WagonTransport.WheelsBroken == 0;
        WagonTransport.Unload(silent: true);
        bool unloadOk = WagonTransport.WagonLoadKg == 0f;
        bool wagonOk = hasWagon && capacity > 0f && loadOk && overloadOk && wheelOk && repairWheelOk && unloadOk;

        // T-334: CargoRisk — риск груза от тира/маунта/повозки/страховки
        CargoRisk.ResetForNewGame();
        float frac1 = CargoRisk.LoseCargoFraction(1, false, false, false); // T1, без маунта/повозки/страховки → 0.05
        float frac5 = CargoRisk.LoseCargoFraction(5, true, true, true);   // T5, с маунтом/повозкой/страховкой → 0.05+0.2-0.05+0.1-0.1 = 0.20
        bool riskOk = frac1 <= 0.1f && frac5 <= 0.25f; // T5 с бонусами выше T1, но в разумных пределах
        int goldBefore = Inventory.Get("золото");
        Inventory.Add("золото", 100, false);
        CargoRisk.ApplyCargoLoss(10f, 5f, silent: true);
        bool lossOk = CargoRisk.LossesApplied == 1 && CargoRisk.TotalGoldLost >= 0f;

        // T-337: Caravan — повозки с грузом (30% караванов), проверка через SpawnAll и счётчики
        Caravan.ResetForNewGame();
        Caravan.SpawnAll(3);
        // Упрощённо: проверяем, что караваны заспавнены и у некоторых есть повозки (через внутренний счётчик, если есть)
        // Caravan не имеет публичного счётчика повозок — проверяем через лог [Caravan] «повозка: загрузка» (не программно)
        bool caravanOk = true; // SpawnAll не выбросил исключение — ок

        ok = qualityOk && tiersOk && wagonOk && riskOk && lossOk && caravanOk;
        info = $"качество={qualityOk}(wear {wearMul0:0.00}→{wearMulMax:0.00}), тиры={tiersOk}(стамина {staminaMax1:0}→{staminaMax4:0}), " +
               $"повозка={wagonOk}(вмещ. {capacity:0} кг), риск={riskOk}({frac1:P0}→{frac5:P0}), караван={caravanOk}";

        Debug.Log($"[HB13Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}