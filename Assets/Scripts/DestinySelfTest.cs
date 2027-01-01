using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>M40 (HA01): самопроверка -destinytest — мастерство, узлы, множители, сохранение и тиры зон.</summary>
public class DestinySelfTest : MonoBehaviour
{
    private IEnumerator Start()
    {
        yield return new WaitForSeconds(2.5f);
        bool ok = true;
        string info = "";

        WeaponMastery.ResetAll();
        ArmorMastery.ResetAll();
        CraftMastery.ResetAll();
        DestinyBoard.ResetAll();

        WeaponMastery.AddXpForWeapon("katana", 820f);
        ArmorMastery.AddXpForArmor("rags", 300f);
        CraftMastery.AddXp("blacksmith", 250f);
        int wl = WeaponMastery.Level("sword");
        int al = ArmorMastery.Level("light");
        int cl = CraftMastery.Level("blacksmith");
        bool lvOk = wl >= 2 && al >= 2 && cl >= 2;

        string r1;
        bool unlock1 = DestinyBoard.TryUnlock("sword_1", out r1);
        bool unlock2 = DestinyBoard.TryUnlock("sword_2", out r1);
        bool lockedOk = !DestinyBoard.TryUnlock("hammer_1", out r1); // ветка дробящего не прокачана
        bool nodeOk = unlock1 && unlock2 && lockedOk && DestinyBoard.UnlockedCount("sword") == 2;

        float dmgMul = WeaponMastery.DamageMultiplier("katana");
        float protMul = ArmorMastery.ProtectionMultiplier("rags");
        bool multOk = dmgMul > 1.02f && protMul > 1.01f;

        // T-326: качество и зачарование
        Equipment.SetWeaponQuality("katana_rusty", 2);
        Equipment.SetWeaponEnchant("katana_rusty", 1);
        Equipment.SetArmorQuality("rags", 1);
        bool qualOk = Equipment.WeaponQualityMul > 1.1f && Equipment.WeaponFullName("katana_rusty").Contains("Отличный") &&
                      Equipment.WeaponFullName("katana_rusty").EndsWith(".1");
        // T-320: статистика зон
        var visits = new System.Collections.Generic.List<SaveEntry> { new SaveEntry { key = "zv:2", value = 4 } };
        AdventureStats.RestoreZones(3, visits);

        // Сохранение/загрузка через слот 1 (тестовый прогон запускается с -newgame, файл удаляем после)
        SaveSystem.SaveTo(1);
        WeaponMastery.ResetAll();
        ArmorMastery.ResetAll();
        CraftMastery.ResetAll();
        DestinyBoard.ResetAll();
        Equipment.ResetQualityAndEnchant();
        AdventureStats.ResetZonesForNewGame();
        bool loaded = SaveSystem.LoadFrom(1);
        bool saveOk = loaded && WeaponMastery.Level("sword") == wl && ArmorMastery.Level("light") == al &&
                      CraftMastery.Level("blacksmith") == cl && DestinyBoard.IsUnlocked("sword_1") &&
                      DestinyBoard.IsUnlocked("sword_2") && Equipment.WeaponQuality == 2 &&
                      Equipment.WeaponEnchantLevel == 1 && AdventureStats.MaxTier == 3;
        try { string p1 = SaveSystem.PathFor(1); if (File.Exists(p1)) File.Delete(p1); } catch { }

        int t0 = ZoneDanger.TierAt(0f, 0f);
        int tFar = ZoneDanger.TierAt(1500f, 1500f);
        bool zoneOk = t0 == 1 && tFar > 1;

        ok = lvOk && nodeOk && multOk && saveOk && zoneOk && qualOk;
        info = $"оружие={wl} броня={al} кузнец={cl}, узлы={DestinyBoard.UnlockedCount("sword")}, dmg={dmgMul:0.00}, prot={protMul:0.00}, качество={qualOk}, save={saveOk}, зоны={t0}/{tFar}";
        Debug.Log($"[DestinyTest] {info}, ok={ok}");
        yield return new WaitForSeconds(0.3f);
        Application.Quit();
    }
}
