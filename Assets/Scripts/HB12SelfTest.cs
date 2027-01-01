using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>M40 (HB12): самопроверка -hb12test — MasteryTicker, ZoneLootScale, ZoneMarkers, ZoneResources, Tools.</summary>
public class HB12SelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.Log("[HB12Test] игрок не найден, ok=False");
            yield return new WaitForSeconds(0.3f);
            Application.Quit();
            yield break;
        }

        // T-309: MasteryTicker — пассивный тик по публичным счётчикам
        WeaponMastery.ResetAll();
        ArmorMastery.ResetAll();
        CraftMastery.ResetAll();
        MasteryTicker.ResetForNewGame();
        string craftBranch = MasteryTicker.WeakestCraftBranch(); // ветка, которую трекер выберет при тике
        SwordCombat.DebugAddHits(400);   // оружие: 400×0.5 = 200 XP → ур. 2; броня: 400×0.25 = 100 XP → ур. 1
        Crafting.CraftCount += 50;       // крафт: 50×1.5 = 75 XP в слабую ветку → ур. 1
        Healing.DebugAddBandages(4);     // бинты: 4×0.75 = 3 XP алхимику
        MasteryTicker.Tick();
        int wl = WeaponMastery.Level(WeaponMastery.BranchOf(Equipment.WeaponId));
        int al = ArmorMastery.Level(ArmorMastery.BranchOf(Equipment.ArmorId));
        int cl = CraftMastery.Level(craftBranch);
        bool tickerOk = wl >= 2 && al >= 1 && cl >= 1;

        // T-313: ZoneLootScale — множители ценности и редкого лута от тира
        bool lootOk = Mathf.Approximately(ZoneLootScale.GoldMul(1), 1.0f) && Mathf.Approximately(ZoneLootScale.GoldMul(5), 2.0f) &&
                      Mathf.Approximately(ZoneLootScale.RareBonus(1), 0f) && Mathf.Approximately(ZoneLootScale.RareBonus(5), 0.32f) &&
                      ZoneLootScale.ScaleGold(60, 3) == 90 && ZoneLootScale.ScaleGold(30, 1) == 30;

        // T-318: ZoneMarkers — границы тиров по сетке, без дублей, обход стабилен
        var bounds = ZoneMarkers.ComputeBoundaries(player.transform.position, 200f);
        var keys = new HashSet<string>();
        foreach (var b in bounds) keys.Add(b.key);
        bool noDupes = keys.Count == bounds.Count;
        ZoneMarkers.Sweep(player.transform.position);
        int markers1 = ZoneMarkers.MarkerCount;
        ZoneMarkers.Sweep(player.transform.position);
        int markers2 = ZoneMarkers.MarkerCount;
        bool markerOk = bounds.Count > 0 && noDupes && markers1 == markers2 && markers1 > 0;

        // T-319: ZoneResources — тирные материалы от добычи/сбора, кламп T5→T4
        Vector3 valley = new Vector3(0f, 0f, 0f); // T1
        int oreDrops = 0;
        int herbDrops = 0;
        for (int i = 0; i < 200; i++)
        {
            string ore = ZoneResources.RollOre(valley);
            if (ore != null) { oreDrops++; if (!ore.StartsWith("руда T1")) oreDrops--; }
            string herb = ZoneResources.RollHerb(valley);
            if (herb != null) { herbDrops++; if (!herb.StartsWith("ткань T1")) herbDrops--; }
        }
        Vector3 far = new Vector3(2000f, 0f, 2000f); // T5 → материал T4
        int farTier = ZoneResources.MaterialTier(ZoneDanger.TierAt(far));
        bool resourceOk = oreDrops > 0 && herbDrops > 0 && farTier == 4;

        // T-323: Tools — тиры, множители, износ, поломка, ремонт, улучшение
        Tools.ResetForNewGame();
        Tools.SetTier(Tools.Kind.Pick, 2);
        bool toolsOk = Mathf.Approximately(Tools.GatherMul(Tools.Kind.Pick), 1.15f) &&
                       Mathf.Approximately(Tools.CraftMul(Tools.Kind.Hammer), 1.0f) &&
                       Mathf.Approximately(Tools.BonusChance(Tools.Kind.Knife), 0.02f) &&
                       Tools.Tier(Tools.Kind.Pick) == 2;

        for (int i = 0; i < 40; i++) Tools.Use(Tools.Kind.Pick); // 40×0.03 = 1.2 > 1 → сломан
        bool brokenOk = Tools.Tier(Tools.Kind.Pick) == 0;

        // Ремонт сломанного: восстанавливает последний рабочий тир (T2), стоит 1+тир сырья этого тира
        Inventory.Add("руда T2", 10, false);
        bool repairedOk = Tools.Repair(Tools.Kind.Pick, silent: true) && Tools.Tier(Tools.Kind.Pick) == 2;

        // Улучшение: 2× сырья текущего тира (руда T2) → T3
        bool upgradedOk = Tools.Upgrade(Tools.Kind.Pick, silent: true) && Tools.Tier(Tools.Kind.Pick) == 3;
        toolsOk = toolsOk && brokenOk && repairedOk && upgradedOk;

        ok = tickerOk && lootOk && markerOk && resourceOk && toolsOk;
        info = $"тикер(оруж={wl},броня={al},ремесло={cl})={tickerOk}, лут={lootOk}, " +
               $"маркеры={markerOk}({markers1} шт.), ресурсы={resourceOk}(руда={oreDrops}/200,ткань={herbDrops}/200), " +
               $"инструменты={toolsOk}";

        Debug.Log($"[HB12Test] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}