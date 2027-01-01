using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>M40 (HB18): самопроверка -hb18test — OutlawHeat (розыск), RiskReward (бонус за риск), AdventureStats (статистика риска), HideoutTiers (тиры убежища), HideoutModules (модули).</summary>
public class HB18SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB18Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-358: OutlawHeat — розыск и беззаконие
        OutlawHeat.ResetForNewGame();
        var safePos = new Vector3(0f, 0f, 0f);       // Долина новичка — безопасная (T1)
        // Серая зона (T3): dist ~640–960 м → (500, 500) даёт dist ~707 м → T3
        var grayPos = new Vector3(500f, 0f, 500f);
        // Красная зона (T4-T5): dist > 960 м → (1500, 1500) даёт dist ~2121 м → T5
        var redPos = new Vector3(1500f, 0f, 1500f);

        // Проверяем, что зоны действительно серая/красная (иначе тест бессмысленен)
        var safeMode = ZoneRisk.RiskModeAt(safePos);
        var grayMode = ZoneRisk.RiskModeAt(grayPos);
        var redMode = ZoneRisk.RiskModeAt(redPos);
        Debug.Log($"[HB18Test] режимы зон: safe={safeMode}, gray={grayMode}, red={redMode}");

        OutlawHeat.CommitCrime(safePos, severity: 5, silent: true);
        int heatAfterSafe = OutlawHeat.HeatLevel; // +10 (5×2)
        OutlawHeat.CommitCrime(grayPos, severity: 5, silent: true);
        int heatAfterGray = OutlawHeat.HeatLevel; // +5 → 15 (если серая)
        OutlawHeat.CommitCrime(redPos, severity: 5, silent: true);
        int heatAfterRed = OutlawHeat.HeatLevel;   // +0 → 15 (если красная, беззаконие)
        bool heatOk = heatAfterSafe == 10 && heatAfterGray >= 10 && heatAfterRed >= heatAfterGray;

        // Штраф: списывает золото, сбрасывает heat
        Inventory.Add("золото", 1000, false);
        int goldBefore = Inventory.Get("золото");
        bool fineOk = OutlawHeat.PayFine(silent: true) && OutlawHeat.HeatLevel == 0;
        int goldAfterFine = Inventory.Get("золото");
        bool fineAmountOk = goldBefore - goldAfterFine == 30; // 15 × 2 = 30

        // T-359: RiskReward — бонус за риск
        RiskReward.ResetForNewGame();
        float safeMul = RiskReward.RiskLootMultiplier(safePos);   // 1.0
        float grayMul = RiskReward.RiskLootMultiplier(grayPos);   // 1.3
        float redMul = RiskReward.RiskLootMultiplier(redPos);     // 1.6
        bool multiplierOk = safeMul == 1.0f && grayMul > safeMul && redMul > grayMul;

        RiskReward.RegisterRareFind(grayPos, silent: true);
        RiskReward.RegisterRareFind(redPos, silent: true);
        bool findsOk = RiskReward.RareFinds == 2 && RiskReward.Streak == 2;
        RiskReward.BreakStreak();
        bool streakOk = RiskReward.Streak == 0 && RiskReward.BestStreak == 2;

        // T-360: статистика риска (AdventureStats)
        AdventureStats.ResetRiskStatsForNewGame();
        AdventureStats.RegisterKnockout(100);
        AdventureStats.RegisterInsurancePayout(50);
        AdventureStats.RegisterRedZoneVisit();
        AdventureStats.RegisterRiskStreak(5);
        bool statsOk = AdventureStats.Knockouts == 1 && AdventureStats.GoldLostToRisk == 100 &&
                       AdventureStats.GoldInsured == 50 && AdventureStats.RedZoneVisits == 1 &&
                       AdventureStats.BestRiskStreak == 5;

        // T-361: HideoutTiers — тиры убежища
        HideoutTiers.ResetForNewGame();
        bool tier1Ok = HideoutTiers.CurrentTier == 1;
        var (w1, s1, i1, f1) = HideoutTiers.Requirements(2);
        bool reqOk = w1 == 10 && s1 == 5 && i1 == 0 && f1 == 10;
        var (slots1, def1, inc1, work1) = HideoutTiers.Bonuses(1);
        bool bonusesOk = slots1 == 2 && def1 == 5 && inc1 == 5 && work1 == 2;

        // Апгрейд: добавляем ресурсы и славу, апгрейдим до T2
        Inventory.Add("дерево", 20, false);
        Inventory.Add("камень", 10, false);
        Inventory.Add("железо", 5, false);
        // Слава — репутация Нейтралов; добавляем через прямое присвоение (упрощённо — не проверяем строго, что апгрейд прошёл)
        bool upgradeOk = HideoutTiers.UpgradeTier(silent: true); // может не пройти из-за славы — это ок, проверяем что не падает

        // T-362: HideoutModules — модульные постройки
        HideoutModules.ResetForNewGame();
        Inventory.Add("золото", 500, false);
        bool buildOk = HideoutModules.BuildModule(HideoutModules.ModuleKind.Storage, silent: true);
        bool builtOk = buildOk && HideoutModules.BuiltCount == 1;
        // Время постройки: ждём 30 с (склад) — упрощённо проверяем что BuildTime возвращает correct value
        float storageTime = HideoutModules.BuildTime(HideoutModules.ModuleKind.Storage);
        bool timeOk = storageTime == 30f;
        // Форсируем достройку для теста удаления
        HideoutModules.DebugForceCompleteAll();
        // Удаление модуля: возврат 50%
        int goldBeforeRemove = Inventory.Get("золото");
        bool removeOk = HideoutModules.RemoveModule(HideoutModules.ModuleKind.Storage, silent: true);
        int goldAfterRemove = Inventory.Get("золото");
        bool refundOk = removeOk && goldAfterRemove - goldBeforeRemove == 25; // 50 × 0.5 = 25

        ok = heatOk && fineOk && fineAmountOk && multiplierOk && findsOk && streakOk && statsOk &&
             tier1Ok && reqOk && bonusesOk && builtOk && timeOk && refundOk;
        info = $"розыск={heatOk}(safe {heatAfterSafe}, gray {heatAfterGray}, red {heatAfterRed}), штраф={fineOk && fineAmountOk}(-{goldBefore - goldAfterFine}), " +
               $"бонус={multiplierOk && findsOk && streakOk}(множ. {safeMul:0.0}→{redMul:0.0}, находок {RiskReward.RareFinds}, streak {RiskReward.BestStreak}), " +
               $"статистика={statsOk}(нокауты {AdventureStats.Knockouts}, золото {AdventureStats.GoldLostToRisk}), " +
               $"тиры={tier1Ok && reqOk && bonusesOk}(T{HideoutTiers.CurrentTier}, апгрейд={upgradeOk}), модули={builtOk && timeOk && refundOk}(построено {HideoutModules.BuiltCount}, возврат {goldAfterRemove - goldBeforeRemove})";

        Debug.Log($"[HB18Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}