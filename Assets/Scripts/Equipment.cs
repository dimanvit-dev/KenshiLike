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
        new ArmorDef { Id = "cloak",   Name = "Плащ",                 Reduction = 0.10f, CooldownMul = 1.00f, MoveMul = 1.00f }, // T-058: защита от среды
    };

    private static readonly List<string> _ownedWeapons = new List<string>();
    private static readonly List<string> _ownedArmors = new List<string>();
    private static string _weaponId = WeaponCatalog[0].Id;
    private static string _armorId = ArmorCatalog[0].Id;
    private static bool _initialized;

    // Износ 0..1: 1 — предмет целый, 0 — разваливается (урон и защита падают).
    private static readonly Dictionary<string, float> _weaponWear = new Dictionary<string, float>();
    private static readonly Dictionary<string, float> _armorWear = new Dictionary<string, float>();
    private static float _lastWearNotice;   // чтобы не спамить предупреждениями об износе

    // Заточка оружия 0..3: +5% урона за уровень, покупается у наковальни.
    private static readonly Dictionary<string, int> _weaponSharp = new Dictionary<string, int>();
    // M40 (T-326): качество и зачарование предметов
    private static readonly Dictionary<string, int> _weaponQuality = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> _armorQuality = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> _weaponEnchant = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> _armorEnchant = new Dictionary<string, int>();
    public const int MaxSharpen = 3;

    public static int WeaponQuality { get { int v; return _weaponQuality.TryGetValue(WeaponId, out v) ? v : 0; } }
    public static int ArmorQuality { get { int v; return _armorQuality.TryGetValue(ArmorId, out v) ? v : 0; } }
    public static int WeaponEnchantLevel { get { int v; return _weaponEnchant.TryGetValue(WeaponId, out v) ? v : 0; } }
    public static int ArmorEnchantLevel { get { int v; return _armorEnchant.TryGetValue(ArmorId, out v) ? v : 0; } }
    public static float WeaponQualityMul => ItemQuality.DamageMul(WeaponQuality) * ItemEnchant.DamageMul(WeaponEnchantLevel);
    public static float ArmorQualityMul => ItemQuality.ArmorMul(ArmorQuality) * ItemEnchant.ArmorMul(ArmorEnchantLevel);

    public static string WeaponFullName(string id)
    {
        int q; _weaponQuality.TryGetValue(id, out q);
        int e; _weaponEnchant.TryGetValue(id, out e);
        string nm = WeaponName(id);
        if (q > 0) nm += " [" + ItemQuality.Name(q) + "]";
        return nm + ItemEnchant.Suffix(e);
    }

    public static void SetWeaponQuality(string id, int q) { if (!string.IsNullOrEmpty(id)) _weaponQuality[id] = Mathf.Clamp(q, 0, ItemQuality.Max); }
    public static void SetArmorQuality(string id, int q) { if (!string.IsNullOrEmpty(id)) _armorQuality[id] = Mathf.Clamp(q, 0, ItemQuality.Max); }
    public static void SetWeaponEnchant(string id, int e) { if (!string.IsNullOrEmpty(id)) _weaponEnchant[id] = ItemEnchant.Clamp(e); }
    public static void SetArmorEnchant(string id, int e) { if (!string.IsNullOrEmpty(id)) _armorEnchant[id] = ItemEnchant.Clamp(e); }
    public static int WeaponQualityOf(string id) { int v; return _weaponQuality.TryGetValue(id, out v) ? v : 0; }
    public static int ArmorQualityOf(string id) { int v; return _armorQuality.TryGetValue(id, out v) ? v : 0; }

    public static List<SaveEntry> QualitySnapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _weaponQuality) list.Add(new SaveEntry { key = "wq:" + kv.Key, value = kv.Value });
        foreach (var kv in _armorQuality) list.Add(new SaveEntry { key = "aq:" + kv.Key, value = kv.Value });
        foreach (var kv in _weaponEnchant) list.Add(new SaveEntry { key = "we:" + kv.Key, value = kv.Value });
        foreach (var kv in _armorEnchant) list.Add(new SaveEntry { key = "ae:" + kv.Key, value = kv.Value });
        return list;
    }

    public static void RestoreQuality(List<SaveEntry> saved)
    {
        _weaponQuality.Clear(); _armorQuality.Clear(); _weaponEnchant.Clear(); _armorEnchant.Clear();
        if (saved == null) return;
        foreach (var e in saved)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || e.key.Length < 4) continue;
            string id = e.key.Substring(3);
            if (e.key.StartsWith("wq:")) _weaponQuality[id] = Mathf.Clamp(e.value, 0, ItemQuality.Max);
            else if (e.key.StartsWith("aq:")) _armorQuality[id] = Mathf.Clamp(e.value, 0, ItemQuality.Max);
            else if (e.key.StartsWith("we:")) _weaponEnchant[id] = ItemEnchant.Clamp(e.value);
            else _armorEnchant[id] = ItemEnchant.Clamp(e.value);
        }
    }

    public static void ResetQualityAndEnchant() { _weaponQuality.Clear(); _armorQuality.Clear(); _weaponEnchant.Clear(); _armorEnchant.Clear(); }

    public static WeaponDef Weapon => FindWeapon(_weaponId) ?? WeaponCatalog[0];
    public static ArmorDef Armor => FindArmor(_armorId) ?? ArmorCatalog[0];
    public static string WeaponId => Weapon.Id;
    public static string ArmorId => Armor.Id;

    /// <summary>Состояние оружия в руках: 1 — новое, 0 — убитое.</summary>
    public static float WeaponDurability => WearOf(_weaponWear, WeaponId);

    /// <summary>Состояние надетой брони: 1 — целая, 0 — держится на честном слове.</summary>
    public static float ArmorDurability => WearOf(_armorWear, ArmorId);

    /// <summary>Износ снижает урон: целое оружие ×1.0, убитое ×0.6.</summary>
    public static float WeaponDamageMul => 0.6f + 0.4f * WeaponDurability;

    /// <summary>Износ снижает защиту брони: целая ×1.0, разбитая ×0.5 от паспортной.</summary>
    public static float ArmorReductionMul => 0.5f + 0.5f * ArmorDurability;

    /// <summary>Износ оружия от удара (0.35% за попадание ≈ 285 ударов до нуля).</summary>
    public static void WearWeapon(float amount)
    {
        // T-329 (HB13): качество и зачарование снижают скорость износа
        float now = Mathf.Clamp01(WearOf(_weaponWear, WeaponId) - QualityWear.ApplyWear(Mathf.Max(0f, amount), WeaponQuality, WeaponEnchantLevel) * ItemQuality.WearMul(WeaponQuality));
        _weaponWear[WeaponId] = now;
        if (now < 0.15f && Time.time - _lastWearNotice > 30f)
        {
            _lastWearNotice = Time.time;
            ControlsHint.Notice($"{Weapon.Name} затупилось — ремонт у наковальни (2 железа)");
        }
    }

    /// <summary>Износ брони от пропущенного урона.</summary>
    public static void WearArmor(float amount)
    {
        // T-329 (HB13): качество и зачарование снижают скорость износа
        float now = Mathf.Clamp01(WearOf(_armorWear, ArmorId) - QualityWear.ApplyWear(Mathf.Max(0f, amount), ArmorQuality, ArmorEnchantLevel) * ArmorMastery.WearResist(ArmorId) * ItemQuality.WearMul(ArmorQuality));
        _armorWear[ArmorId] = now;
        if (now < 0.15f && Time.time - _lastWearNotice > 30f)
        {
            _lastWearNotice = Time.time;
            ControlsHint.Notice($"{Armor.Name} разбита — ремонт у наковальни (2 железа)");
        }
    }

    /// <summary>Уровень заточки оружия в руках (0..3).</summary>
    public static int WeaponSharpen
    {
        get
        {
            int v;
            return _weaponSharp.TryGetValue(WeaponId, out v) ? v : 0;
        }
    }

    /// <summary>Множитель урона от заточки: +5% за уровень (мастерство ветки усиливает эффект).</summary>
    public static float WeaponSharpMul => 1f + 0.05f * WeaponSharpen * WeaponMastery.SharpeningBonus(WeaponId);

    /// <summary>
    /// Заточить оружие у наковальни: 2 железа и 30 золота за уровень, максимум 3 (+15% урона).
    /// </summary>
    public static bool SharpenEquipped(bool silent = false)
    {
        if (WeaponSharpen >= MaxSharpen)
        {
            if (!silent) ControlsHint.Notice($"{Weapon.Name} уже заточено до предела (+{MaxSharpen * 5}%)");
            return false;
        }
        // T-308: мастерство кузнеца снижает стоимость заточки
        // T-329 (HB13): качество и зачарование оружия тоже снижают стоимость
        float costMul = CraftMastery.CostMultiplier("blacksmith") * QualityWear.SharpenCostMul(WeaponQuality, WeaponEnchantLevel);
        int ironCost = Mathf.Max(1, Mathf.RoundToInt(2f * costMul));
        int goldCost = Mathf.Max(5, Mathf.RoundToInt(30f * costMul));
        if (Inventory.Get("железо") < ironCost)
        {
            if (!silent) ControlsHint.Notice($"Для заточки нужно {ironCost} железа");
            return false;
        }
        if (Inventory.Get("золото") < goldCost)
        {
            if (!silent) ControlsHint.Notice($"Для заточки нужно {goldCost} золота");
            return false;
        }

        Inventory.Remove("железо", ironCost);
        Inventory.Remove("золото", goldCost);
        _weaponSharp[WeaponId] = WeaponSharpen + 1;
        CraftMastery.AddXp("blacksmith", 10f + WeaponSharpen * 4f);

        GameAudio.PlayAt(PlayerPos(), GameAudio.Hit, 0.45f, 1.5f);
        if (!silent) ControlsHint.Notice($"{Weapon.Name} заточено: +{WeaponSharpen * 5}% урона");
        return true;
    }

    /// <summary>T-034: бесплатная заточка мастером (без железа/золота, кулдаун на стороне Trader).</summary>
    public static bool SharpenEquippedFree(bool silent = false)
    {
        if (WeaponSharpen >= MaxSharpen)
        {
            if (!silent) ControlsHint.Notice($"{Weapon.Name} уже заточено до предела (+{MaxSharpen * 5}%)");
            return false;
        }
        _weaponSharp[WeaponId] = WeaponSharpen + 1;
        GameAudio.PlayAt(PlayerPos(), GameAudio.Hit, 0.45f, 1.5f);
        if (!silent) ControlsHint.Notice($"Мастер заточил {Weapon.Name}: +{WeaponSharpen * 5}% урона");
        return true;
    }

    /// <summary>Ремонт надетого снаряжения за 2 железа (наковальня/верстак).</summary>
    public static bool RepairEquipped(bool silent = false)
    {
        bool weaponBad = WeaponDurability < 0.999f;
        bool armorBad = ArmorDurability < 0.999f;
        if (!weaponBad && !armorBad)
        {
            if (!silent) ControlsHint.Notice("Снаряжение и так целое");
            return false;
        }
        // T-308: мастерство кузнеца снижает стоимость ремонта
        // T-329 (HB13): среднее качество/зачарование оружия и брони тоже снижает стоимость
        float qualityMul = 0.5f * (QualityWear.RepairCostMul(WeaponQuality, WeaponEnchantLevel) + QualityWear.RepairCostMul(ArmorQuality, ArmorEnchantLevel));
        float costMul = CraftMastery.CostMultiplier("blacksmith") * qualityMul;
        int ironCost = Mathf.Max(1, Mathf.RoundToInt(2f * costMul));
        if (Inventory.Get("железо") < ironCost)
        {
            if (!silent) ControlsHint.Notice($"Для ремонта нужно {ironCost} железа");
            return false;
        }

        Inventory.Remove("железо", ironCost);
        _weaponWear[WeaponId] = 1f;
        _armorWear[ArmorId] = 1f;
        CraftMastery.AddXp("blacksmith", 8f);
        CraftMastery.AddXp(ArmorMastery.BranchOf(ArmorId) == "heavy" ? "blacksmith" : "tailor", 6f);
        GameAudio.PlayAt(PlayerPos(), GameAudio.Hit, 0.5f, 1.25f);
        if (!silent) ControlsHint.Notice($"Снаряжение отремонтировано ({ironCost} железа)");
        return true;
    }

    private static float WearOf(Dictionary<string, float> map, string id)
    {
        float v;
        return map.TryGetValue(id, out v) ? Mathf.Clamp01(v) : 1f;
    }

    private static Vector3 PlayerPos()
    {
        var p = GameObject.Find("Player");
        return p != null ? p.transform.position + Vector3.up : Vector3.zero;
    }

    /// <summary>Снимок износа для сохранения (проценты 0..100).</summary>
    public static List<SaveEntry> WearSnapshot()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _weaponWear) list.Add(new SaveEntry { key = "w:" + kv.Key, value = Mathf.RoundToInt(kv.Value * 100f) });
        foreach (var kv in _armorWear) list.Add(new SaveEntry { key = "a:" + kv.Key, value = Mathf.RoundToInt(kv.Value * 100f) });
        foreach (var kv in _weaponSharp) list.Add(new SaveEntry { key = "s:" + kv.Key, value = kv.Value });
        return list;
    }

    public static void RestoreWear(List<SaveEntry> saved)
    {
        if (saved == null) return;
        foreach (var e in saved)
        {
            if (e == null || string.IsNullOrEmpty(e.key) || e.key.Length < 3) continue;
            string id = e.key.Substring(2);
            if (e.key.StartsWith("w:")) _weaponWear[id] = Mathf.Clamp01(e.value / 100f);
            else if (e.key.StartsWith("a:")) _armorWear[id] = Mathf.Clamp01(e.value / 100f);
            else _weaponSharp[id] = Mathf.Clamp(e.value, 0, MaxSharpen);
        }
    }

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
        // T-326: качество и зачарование при получении/крафте
        int q = ItemQuality.Roll(id, CraftMastery.QualityBonus("blacksmith"));
        _weaponQuality[id] = q;
        _weaponEnchant[id] = ItemEnchant.Roll(id, q);
        return true;
    }

    public static bool UnlockArmor(string id)
    {
        EnsureDefaults();
        if (FindArmor(id) == null || _ownedArmors.Contains(id)) return false;
        _ownedArmors.Add(id);
        string branch = ArmorMastery.BranchOf(id) == "heavy" ? "blacksmith" : "tailor";
        int q = ItemQuality.Roll(id, CraftMastery.QualityBonus(branch));
        _armorQuality[id] = q;
        _armorEnchant[id] = ItemEnchant.Roll(id, q);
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
