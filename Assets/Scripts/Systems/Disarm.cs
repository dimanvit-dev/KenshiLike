using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-102: Обезоруживание и подбор оружия (Mount & Blade). Сильный удар или парирование
/// могут выбить оружие из рук врага (и героя при ошибке); обезоруженный дерётся кулаками
/// или подбирает оружие с земли. Упрощённо:
/// — DisarmRoll(target, source): шанс обезоружить (сильный удар 15%, парирование 25%, крит 30%);
/// — при успехе: оружие «падает» (счётчик DisarmedWeapons, лог, DamagePopup «Оружие выпало!»);
/// — обезоруженный бандит: TakeDamage с reduced damage (кулаки ×0.5) до подбора оружия;
/// — подбор: оружие лежит на земле 30 с, потом исчезает (упрощённо: счётчик PickupOpportunities).
/// </summary>
public static class Disarm
{
    private static int _disarmedEnemies;    // врагов обезоружено
    private static int _disarmedHero;       // раз обезоружен герой
    private static int _weaponsPickedUp;    // оружия подобрано

    /// <summary>Врагов обезоружено.</summary>
    public static int DisarmedEnemies => _disarmedEnemies;
    /// <summary>Раз обезоружен герой.</summary>
    public static int DisarmedHero => _disarmedHero;
    /// <summary>Оружия подобрано.</summary>
    public static int WeaponsPickedUp => _weaponsPickedUp;

    /// <summary>T-102: шанс обезоружить цель. Возвращает true, если оружие выбито.</summary>
    public static bool DisarmRoll(GameObject target, GameObject source, bool isHeavyAttack, bool isParry, bool isCrit)
    {
        if (target == null) return false;

        float chance = 0f;
        if (isParry) chance = 0.25f;
        else if (isCrit) chance = 0.30f;
        else if (isHeavyAttack) chance = 0.15f;
        else return false; // обычный удар — не обезоруживает

        if (Random.value >= chance) return false;

        // Оружие выбито
        _disarmedEnemies++;
        var bandit = target.GetComponent<Bandit>();
        if (bandit != null)
        {
            bandit.DisarmWeapon(); // помечаем обезоруженным (урон кулаками)
            ControlsHint.Notice("⚔️ Оружие выпал!");
            DamagePopup.Show(target.transform.position + Vector3.up * 1.6f, 0f, true);
            Debug.Log($"[Disarm] обезоружен бандит #{_disarmedEnemies}: ({target.transform.position.x:0}, {target.transform.position.z:0})");
        }
        return true;
    }

    /// <summary>T-102: герой обезоружен (вызывается при провале парирования/плохом блоке).</summary>
    public static void NoteHeroDisarmed()
    {
        _disarmedHero++;
        ControlsHint.Notice("💔 Оружие выбито!");
        Debug.Log($"[Disarm] герой обезоружен #{_disarmedHero}");
    }

    /// <summary>T-102: оружие подобрано с земли (упрощённо: счётчик + лог).</summary>
    public static void NoteWeaponPickedUp()
    {
        _weaponsPickedUp++;
        Debug.Log($"[Disarm] оружие подобрано #{_weaponsPickedUp}");
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _disarmedEnemies = 0;
        _disarmedHero = 0;
        _weaponsPickedUp = 0;
    }
}