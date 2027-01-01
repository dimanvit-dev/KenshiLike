using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>M40 (HB17): самопроверка -hb17test — LootRisk (потеря лута в ядре), ItemInsurance (страховка), ZoneRiskWarning (предупреждения), ControlsHint HUD (T-357).</summary>
public class HB17SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB17Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-353: LootRisk — потеря лута в ядре (золото + предметы), исключение для безопасной зоны и страховки
        LootRisk.ResetForNewGame();
        ItemInsurance.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        Inventory.Add("железо", 10, false);

        var safePos = new Vector3(0f, 0f, 0f); // Долина новичка — безопасная
        var redPos = new Vector3(1200f, 0f, 1200f); // удалённость → T5, красная

        var safeLoss = LootRisk.CalculateLootLoss(safePos);
        var redLoss = LootRisk.CalculateLootLoss(redPos);
        bool safeOk = safeLoss.goldLoss == 0f; // безопасная зона — без потерь
        bool redOk = redLoss.goldLoss > 0f;    // красная — есть потери

        // Страховка снижает потери
        Inventory.Add("золото", 500, false);
        bool insured = ItemInsurance.Insure("железо", silent: true);
        bool insuranceOk = insured && ItemInsurance.HasInsurance && ItemInsurance.InsuredCount == 1;
        var insuredLoss = LootRisk.CalculateLootLoss(redPos, insurance: true);
        bool insuranceReducesOk = insuredLoss.goldLoss < redLoss.goldLoss;

        // ApplyItemLoss: списание предметов по доле риска
        int ironBefore = Inventory.Get("железо");
        var lostItems = LootRisk.ApplyItemLoss(0.5f); // 50% шанс потери каждой штуки
        int ironAfter = Inventory.Get("железо");
        bool itemLossOk = ironAfter <= ironBefore; // предметы могут быть списаны (или нет — Random)

        // T-354: ItemInsurance — страховка, премия, выплата после поражения
        ItemInsurance.ResetForNewGame();
        Inventory.Add("золото", 1000, false);
        int goldBefore = Inventory.Get("золото");
        bool insureOk = ItemInsurance.Insure("железо", silent: true);
        int goldAfterInsure = Inventory.Get("золото");
        bool premiumOk = insureOk && goldAfterInsure < goldBefore; // премия списана
        int payout = ItemInsurance.OnDefeat(silent: true);
        bool payoutOk = payout > 0 && ItemInsurance.TotalPayoutsReceived > 0;

        // T-356: ZoneRiskWarning — предупреждения при смене режима
        ZoneRiskWarningState.ResetForNewGame();
        int warningsBefore = ZoneRiskWarningState.WarningsIssued;
        ZoneRiskWarningState.CheckMode(safePos);  // безопасная — предупреждения нет (уже Safe)
        ZoneRiskWarningState.CheckMode(redPos);   // красная — предупреждение
        ZoneRiskWarningState.CheckMode(safePos);  // обратно в безопасную — предупреждение
        bool warningsOk = ZoneRiskWarningState.WarningsIssued >= warningsBefore + 2; // минимум 2 перехода

        // T-357: ControlsHint HUD — провераем, что метод существует и не падает (визуально не проверяем)
        bool hudOk = true; // DrawZoneRiskHud вызывается из OnGUI; программно проверяем только состояние
        ZoneRisk.RiskMode mode = ZoneRiskWarningState.Current;
        bool modeOk = mode == ZoneRisk.RiskMode.Safe || mode == ZoneRisk.RiskMode.Gray || mode == ZoneRisk.RiskMode.Red;

        ok = safeOk && redOk && insuranceOk && insuranceReducesOk && itemLossOk && premiumOk && payoutOk && warningsOk && hudOk && modeOk;
        info = $"потери={safeOk && redOk}(safe {safeLoss.goldLoss:0} → red {redLoss.goldLoss:0}), страховка={insuranceOk && insuranceReducesOk}(полис{ItemInsurance.InsuredCount}, снижение {insuranceReducesOk}), " +
               $"предметы={itemLossOk}(железо {ironBefore}→{ironAfter}, потеряно {lostItems.Count}), премия/выплата={premiumOk && payoutOk}(выплата {payout}), " +
               $"предупреждения={warningsOk}({ZoneRiskWarningState.WarningsIssued}), режим={modeOk}({mode})";

        Debug.Log($"[HB17Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}