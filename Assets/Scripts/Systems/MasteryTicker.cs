using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-309 (HB12): автоматический трекер мастерства — пассивный тик по публичным счётчикам
/// (SwordCombat.HitsLanded, Crafting.CraftCount, Healing.BandagesUsed, Equipment.WeaponId/ArmorId).
/// Начисляет небольшой бонусный XP поверх прямых хуков ядра, не требуя правок ядра:
/// — попадание: XP ветки оружия (Equipment.WeaponId) + XP ветки брони (Equipment.ArmorId), если броня надета;
/// — крафт: XP в наименее прокачанную ветку ремесла (эвристика «растём в слабом»);
/// — перевязка бинтом: XP ветки «алхимик» (бинты — её же рецепт).
/// </summary>
public static class MasteryTicker
{
    /// <summary>Бонусный XP за попадание (ветка оружия).</summary>
    public const float XpPerHit = 0.5f;
    /// <summary>Бонусный XP за попадание при надетой броне (ветка брони).</summary>
    public const float XpPerArmorHit = 0.25f;
    /// <summary>Бонусный XP за крафт (в слабую ветку ремесла).</summary>
    public const float XpPerCraft = 1.5f;
    /// <summary>Бонусный XP за перевязку бинтом (ветка алхимика).</summary>
    public const float XpPerBandage = 0.75f;

    private static int _lastHits;
    private static int _lastCrafts;
    private static int _lastBandages;

    /// <summary>Сколько тиков сделано (для самопроверки).</summary>
    public static int TickCount { get; private set; }

    /// <summary>Наименее прокачанная ветка ремесла: крафт-опыт трекера уходит туда, где слабее.</summary>
    public static string WeakestCraftBranch()
    {
        string best = CraftMastery.BranchIds[0];
        float bestXp = float.MaxValue;
        foreach (string b in CraftMastery.BranchIds)
        {
            float xp = CraftMastery.Xp(b);
            if (xp < bestXp) { bestXp = xp; best = b; }
        }
        return best;
    }

    /// <summary>Один тик: сравнить счётчики с прошлым тиком и начислить разницу.</summary>
    public static void Tick()
    {
        TickCount++;

        int hits = SwordCombat.HitsLanded;
        if (hits > _lastHits)
        {
            int d = hits - _lastHits;
            _lastHits = hits;
            // Ветка оружия — по тому, что в руках; ветка брони — по надетой броне
            WeaponMastery.AddXpForWeapon(Equipment.WeaponId, XpPerHit * d);
            string armorId = Equipment.ArmorId;
            if (!string.IsNullOrEmpty(armorId) && armorId != "none")
                ArmorMastery.AddXpForArmor(armorId, XpPerArmorHit * d);
        }

        int crafts = Crafting.CraftCount;
        if (crafts > _lastCrafts)
        {
            int d = crafts - _lastCrafts;
            _lastCrafts = crafts;
            CraftMastery.AddXp(WeakestCraftBranch(), XpPerCraft * d);
        }

        int bandages = Healing.BandagesUsed;
        if (bandages > _lastBandages)
        {
            int d = bandages - _lastBandages;
            _lastBandages = bandages;
            CraftMastery.AddXp("alchemist", XpPerBandage * d);
        }
    }

    /// <summary>Новая игра: базовые линии счётчиков = текущим значениям (без всплеска XP).</summary>
    public static void ResetForNewGame()
    {
        _lastHits = SwordCombat.HitsLanded;
        _lastCrafts = Crafting.CraftCount;
        _lastBandages = Healing.BandagesUsed;
        TickCount = 0;
    }
}

/// <summary>Драйвер T-309: раз в секунду дёргает MasteryTicker.Tick().</summary>
public class MasteryTickerDriver : MonoBehaviour
{
    private float _accum;

    private void Update()
    {
        _accum += Time.deltaTime;
        if (_accum < 1f) return;
        _accum = 0f;
        MasteryTicker.Tick();
    }
}