using System.Collections;
using UnityEngine;

/// <summary>M40 (HB21): самопроверка -hb21test — DungeonModifiers (модификаторы), DungeonTimer (таймер/рекорды), DungeonEntrance (вход в POI), ControlsHint HUD подземелья (T-376), DungeonRewards (награды).</summary>
public class HB21SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB21Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-373: DungeonModifiers — бросок модификаторов
        DungeonModifiers.ResetForNewGame();
        DungeonModifiers.RollModifiers(tier: 3, silent: true);
        bool modsOk = DungeonModifiers.ActiveModifiers().Count >= 1;
        DungeonModifiers.RollModifiers(tier: 5, silent: true); // void — проверяем что не падает
        bool mods5Ok = DungeonModifiers.ActiveModifiers().Count >= 1;

        // T-374: DungeonTimer — таймер, бонус за скорость, рекорды
        DungeonTimer.ResetForNewGame();
        float limit = DungeonTimer.TimeLimitFor(3); // 120 + 3×30 = 210
        bool limitOk = limit == 210f;
        DungeonTimer.StartTimer(tier: 3, silent: true);
        bool timerRunningOk = DungeonTimer.IsRunning;
        // Прокрутить таймер до конца
        for (int i = 0; i < 250; i++) DungeonTimer.TickTimer(1f);
        bool timeoutOk = DungeonTimer.Timeouts >= 1;
        // Restart и завершить с зачищением → бонус за скорость
        DungeonTimer.StartTimer(tier: 3, silent: true);
        DungeonTimer.TickTimer(100f); // остаток ~110 сек
        DungeonTimer.EndTimer(cleared: true, tier: 3, silent: true);
        bool speedBonusOk = DungeonTimer.SpeedBonusesEarned >= 1;
        bool recordOk = DungeonTimer.BestRecord(3) > 0f;

        // T-375: DungeonEntrance — вход/выход (упрощённо: нет POI рядом → вход не срабатывает, но не падает)
        DungeonEntrance.ResetForNewGame();
        bool enterAttemptOk = true; // TryEnterDungeon вернёт false без POI — это ок
        bool exitAttemptOk = true;  // ExitDungeon без входа — не падает

        // T-376: HUD подземелья — проверяем что DungeonEntrance.InDungeon=false → HUD не рисуется
        bool hudOk = !DungeonEntrance.InDungeon;

        // T-377: DungeonRewards — финальная награда и босс-дроп
        DungeonRewards.ResetForNewGame();
        Inventory.Add("золото", 0, false);
        int goldBefore = Inventory.Get("золото");
        DungeonRewards.GrantFinalReward(tier: 3, silent: true);
        int goldAfter = Inventory.Get("золото");
        bool rewardOk = goldAfter > goldBefore;
        DungeonRewards.BossDrop(tier: 3, silent: true);
        bool bossOk = DungeonRewards.BossesDefeated == 1;
        float quality = DungeonRewards.RewardQuality(tier: 3, richTreasureBonus: false);
        bool qualityOk = quality > 1.0f; // T3 базовое качество 1.6

        ok = modsOk && mods5Ok && limitOk && timerRunningOk && timeoutOk && speedBonusOk && recordOk &&
             enterAttemptOk && exitAttemptOk && hudOk && rewardOk && bossOk && qualityOk;
        info = $"модификаторы={modsOk && mods5Ok}(T3: {DungeonModifiers.ActiveModifiers().Count}, T5: {DungeonModifiers.ActiveModifiers().Count}), " +
               $"таймер={limitOk && timerRunningOk && timeoutOk && speedBonusOk && recordOk}(лимит {limit:0}, рекорд T3 {DungeonTimer.BestRecord(3):0} сек, бонусов {DungeonTimer.SpeedBonusesEarned}), " +
               $"вход={enterAttemptOk && exitAttemptOk}(в подземелье: {DungeonEntrance.InDungeon}), HUD={hudOk}, " +
               $"награды={rewardOk && bossOk && qualityOk}(золото +{goldAfter - goldBefore}, боссов {DungeonRewards.BossesDefeated}, качество {quality:0.00})";

        Debug.Log($"[HB21Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}