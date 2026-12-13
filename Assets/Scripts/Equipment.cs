using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Каталог оружия и брони игрока + текущая экипировка и «рюкзак» снаряжения.
/// Данные чистые: урон, задержка удара, дальность, снижение урона. Множители статов
/// применяет SwordCombat, поэтому балансировка живёт в одном месте.
/// В духе Kenshi: тяжёлая броня защищает, но замедляет удар; длинное оружие достаёт
/// дальше, быстрое — бьёт чаще.
/// </summary>
public static class Equipment
{
    public class WeaponDef
    {
        public string Id;
        public string Name;
        public float Damage;     // базовый урон одного удара
        public float Cooldown;   // базовая задержка между ударами, с
        public float Range;      // дальность удара, м
    }

    public class ArmorDef
    {
        public string Id;
        public string Name;
        public float Reduction;    // доля погашенного входящего урона, 0..0.6
        public float CooldownMul;  // плата за вес: множитель задержки удара
        public float MoveMul;      // плата за вес: множитель скорости ходьбы и бега
    }

    // Ржавая катана = базовая точка баланса: 40 урона при 80 HP у волка — два удара,
    // как в прототипе до экипировки. Дальше оружие усиливается по урону/скорости/дальности.
    public static readonly WeaponDef[] WeaponCatalog =
    {
        new WeaponDef { Id = "katana_rusty", Name = "Ржавая катана",   Damage = 40f, Cooldown = 0.55f, Range = 2.6f },
        new WeaponDef { Id = "katana",       Name = "Катана",          Damage = 46f, Cooldown = 0.50f, Range = 2.7f },
        new WeaponDef { Id = "wakizashi",    Name = "Вакидзаси",       Damage = 34f, Cooldown = 0.34f, Range = 2.2f },
        new WeaponDef { Id = "spear",        Name = "Копьё",           Damage = 42f, Cooldown = 0.70f, Range = 3.6f },
        new WeaponDef { Id = "staff",        Name = "Посох странника", Damage = 36f, Cooldown = 0.45f, Range = 3.0f },
        new WeaponDef { Id = "naginata",     Name = "Нагината",        Damage = 54f, Cooldown = 0.95f, Range = 3.9f },
        new WeaponDef { Id = "sickle",       Name = "Серп",            Damage = 26f, Cooldown = 0.30f, Range = 2.0f },
        // Кузнечный тяжёлый молот: медленный, но самый сильный удар в ближнем бою
        new WeaponDef { Id = "hammer",       Name = "Кувалда",         Damage = 68f, Cooldown = 1.05f, Range = 2.5f },
        // Уникальная награда Стража руин: только с босса, у торговцев не продаётся
        new WeaponDef { Id = "guardian_blade", Name = "Клинок стража", Damage = 62f, Cooldown = 0.60f, Range = 3.0f },
    };

    public static readonly ArmorDef[] ArmorCatalog =
    {
        new ArmorDef { Id = "rags",    Name = "Лохмотья",           Reduction = 0.00f, CooldownMul = 1.00f, MoveMul = 1.00f },
        new ArmorDef { Id = "leather", Name = "Кожаная броня",      Reduction = 0.15f, CooldownMul = 1.04f, MoveMul = 0.99f },
        new ArmorDef { Id = "padded",  Name = "Стёганка",           Reduction = 0.22f, CooldownMul = 1.07f, MoveMul = 0.98f },
        new ArmorDef { Id = "chain",   Name = "Кольчуга",           Reduction = 0.28f, CooldownMul = 1.10f, MoveMul = 0.96f },
        new ArmorDef { Id = "scale",   Name = "Чешуйчатая броня",   Reduction = 0.36f, CooldownMul = 1.14f, MoveMul = 0.94f },
        new ArmorDef { Id = "lacquer", Name = "Лакированная броня", Reduction = 0.42f, CooldownMul = 1.18f, MoveMul = 0.92f },
        new ArmorDef { Id = "plate",   Name = "Самурайские латы",   Reduction = 0.52f, CooldownMul = 1.28f, MoveMul = 0.88f },
    };

    private static readonly List<string> _ownedWeapons = new List<string>();
    private static readonly List<string> _ownedArmors = new List<string>();
    private static string _weaponId = WeaponCatalog[0].Id;
    private static string _armorId = ArmorCatalog[0].Id;
    private static bool _initialized;

    public static WeaponDef Weapon => FindWeapon(_weaponId) ?? WeaponCatalog[0];
    public static ArmorDef Armor => FindArmor(_armorId) ?? ArmorCatalog[0];
    public static string WeaponId => Weapon.Id;
    public static string ArmorId => Armor.Id;

    public static IReadOnlyList<string> OwnedWeapons => _ownedWeapons;
    public static IReadOnlyList<string> OwnedArmors => _ownedArmors;

    /// <summary>Новая игра: в руках ржавая катана, на плечах лохмотья.</summary>
    public static void EnsureDefaults()
    {
        if (_initialized) return;
        _initialized = true;

        _ownedWeapons.Clear();
        _ownedArmors.Clear();
        _ownedWeapons.Add(WeaponCatalog[0].Id);
        _ownedArmors.Add(ArmorCatalog[0].Id);
        _weaponId = WeaponCatalog[0].Id;
        _armorId = ArmorCatalog[0].Id;
    }

    public static WeaponDef FindWeapon(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var w in WeaponCatalog)
            if (w.Id == id) return w;
        return null;
    }

    public static ArmorDef FindArmor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var a in ArmorCatalog)
            if (a.Id == id) return a;
        return null;
    }

    public static string WeaponName(string id) => FindWeapon(id)?.Name ?? id;
    public static string ArmorName(string id) => FindArmor(id)?.Name ?? id;

    /// <summary>Положить оружие в рюкзак. true — предмет новый (для уведомления).</summary>
    public static bool UnlockWeapon(string id)
    {
        EnsureDefaults();
        if (FindWeapon(id) == null || _ownedWeapons.Contains(id)) return false;
        _ownedWeapons.Add(id);
        return true;
    }

    public static bool UnlockArmor(string id)
    {
        EnsureDefaults();
        if (FindArmor(id) == null || _ownedArmors.Contains(id)) return false;
        _ownedArmors.Add(id);
        return true;
    }

    /// <summary>N-4 (Agent B): убрать проданное снаряжение из рюкзака; если продали надетое — переключение на имеющееся.</summary>
    public static bool RemoveWeapon(string id)
    {
        EnsureDefaults();
        if (string.IsNullOrEmpty(id) || !_ownedWeapons.Remove(id)) return false;
        if (_weaponId == id)
            _weaponId = _ownedWeapons.Count > 0 ? _ownedWeapons[_ownedWeapons.Count - 1] : WeaponCatalog[0].Id;
        return true;
    }

    /// <summary>N-4 (Agent B): то же для брони.</summary>
    public static bool RemoveArmor(string id)
    {
        EnsureDefaults();
        if (string.IsNullOrEmpty(id) || !_ownedArmors.Remove(id)) return false;
        if (_armorId == id)
            _armorId = _ownedArmors.Count > 0 ? _ownedArmors[_ownedArmors.Count - 1] : ArmorCatalog[0].Id;
        return true;
    }

    public static bool EquipWeapon(string id)
    {
        EnsureDefaults();
        if (!_ownedWeapons.Contains(id)) return false;
        _weaponId = id;
        return true;
    }

    public static bool EquipArmor(string id)
    {
        EnsureDefaults();
        if (!_ownedArmors.Contains(id)) return false;
        _armorId = id;
        return true;
    }

    /// <summary>Следующее/предыдущее оружие по кругу среди имеющегося.</summary>
    public static bool CycleWeapon(int delta)
    {
        EnsureDefaults();
        return Cycle(_ownedWeapons, _weaponId, delta, EquipWeapon);
    }

    public static bool CycleArmor(int delta)
    {
        EnsureDefaults();
        return Cycle(_ownedArmors, _armorId, delta, EquipArmor);
    }

    private static bool Cycle(List<string> owned, string current, int delta, System.Func<string, bool> equip)
    {
        if (owned.Count < 2) return false;
        int idx = Mathf.Max(0, owned.IndexOf(current));
        int next = ((idx + delta) % owned.Count + owned.Count) % owned.Count;
        return equip(owned[next]);
    }

    /// <summary>
    /// Добыча с убитого бандита: чем он сильнее, тем лучше предмет.
    /// Возвращает id в out-параметрах (null — ничего не выпало).
    /// </summary>
    public static void RollLoot(int banditLevel, out string weaponId, out string armorId)
    {
        weaponId = null;
        armorId = null;

        float roll = Random.value;
        if (roll < 0.50f)
        {
            int tier = Mathf.Clamp(banditLevel / 2, 0, WeaponCatalog.Length - 1);
            weaponId = WeaponCatalog[tier].Id;
        }
        else if (roll < 0.78f)
        {
            int tier = Mathf.Clamp(banditLevel / 3, 0, ArmorCatalog.Length - 1);
            armorId = ArmorCatalog[tier].Id;
        }
    }

    /// <summary>Восстановление из сохранения (порядок и валидность id проверяются).</summary>
    public static void Restore(string weaponId, string armorId, List<string> ownedWeapons, List<string> ownedArmors)
    {
        _initialized = true;
        _ownedWeapons.Clear();
        _ownedArmors.Clear();

        if (ownedWeapons != null)
            foreach (var id in ownedWeapons)
                if (FindWeapon(id) != null && !_ownedWeapons.Contains(id)) _ownedWeapons.Add(id);
        if (ownedArmors != null)
            foreach (var id in ownedArmors)
                if (FindArmor(id) != null && !_ownedArmors.Contains(id)) _ownedArmors.Add(id);

        if (_ownedWeapons.Count == 0) _ownedWeapons.Add(WeaponCatalog[0].Id);
        if (_ownedArmors.Count == 0) _ownedArmors.Add(ArmorCatalog[0].Id);

        _weaponId = _ownedWeapons.Contains(weaponId) ? weaponId : _ownedWeapons[0];
        _armorId = _ownedArmors.Contains(armorId) ? armorId : _ownedArmors[0];
    }
}
