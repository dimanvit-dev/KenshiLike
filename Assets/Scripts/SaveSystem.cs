using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveEntry { public string key; public int value; }

/// <summary>M40 (HB16, T-350): контейнер списка строк для JsonUtility (ордера/заказы).</summary>
[System.Serializable]
public class SaveStringList { public List<string> values = new List<string>(); }

[Serializable]
public class SaveData
{
    public int version = 2;   // 2: статы, экипировка, рюкзак; 1 — старые сейвы без них
    public int playerLevel;
    public int playerXp;          // M30: текущие очки опыта в уровне (классическая прокачка)
    public int banditsKilled;
    public int wolfKills;
    public int wolfProgress;      // устаревшее (до M30, оставлено для чтения старых сейвов)
    public int robotsKilled;      // всего уничтожено роботов руин
    public bool bossKilled;       // Страж руин уже побеждён
    public List<SaveEntry> items = new List<SaveEntry>();
    public List<SaveEntry> quests = new List<SaveEntry>();   // активные и сданные поручения
    public float[] playerPos = new float[3];
    public List<SaveKillRecord> kills = new List<SaveKillRecord>(); // D-04: состояние мира (Agent B)
    public List<SaveEntry> reputation = new List<SaveEntry>();       // фракционная репутация (Agent B)
    public List<SaveEntry> morale = new List<SaveEntry>();             // мораль фракций (T-013, Agent B)
    public List<SaveEntry> chainStages = new List<SaveEntry>();      // этапы цепочек поручений (Agent B)
    public List<SaveEntry> ruins = new List<SaveEntry>();              // разграбленные чанки руин (Agent B)

    // Статы и снаряжение (появились в M1; в старых сохранениях полей нет)
    public int[] statLevels;
    public float[] statXp;
    public string weaponId;
    public string armorId;
    public List<string> ownedWeapons = new List<string>();
    public List<string> ownedArmors = new List<string>();

    public int[] wounds;   // раны: [рука, нога], 0 — цел, 1 — лёгкая, 2 — тяжёлая
    public float hunger = 90f;
    public int days;              // сутки в пустоши (AdventureStats)
    public float travelled;       // пройдено метров
    public float playtime;        // время в игре, секунды
    public List<SaveEntry> wear = new List<SaveEntry>();   // износ снаряжения, проценты
    public List<string> companions = new List<string>();   // наёмники: "уровень|x|z"
    public int tutorialMask;       // M28: пройденные шаги обучения в Долине новичка
    // M40 (T-310): Destiny Board — мастерство веток и открытые узлы
    public List<SaveEntry> weaponMastery = new List<SaveEntry>();
    public List<SaveEntry> armorMastery = new List<SaveEntry>();
    public List<SaveEntry> craftMastery = new List<SaveEntry>();
    public List<string> destinyNodes = new List<string>();
    // M40 (T-326/T-320): качество/зачарование предметов и статистика зон
    public List<SaveEntry> itemQuality = new List<SaveEntry>();
    public int maxZoneTier = 1;
    public List<SaveEntry> zoneVisits = new List<SaveEntry>();
    // M40 (HB13/HB14, T-340): маунт, груз и повозка — тир, выносливость, загрузка, колёса
    public bool mountHas = true;          // есть ли маунт
    public int mountTier = 1;             // тир маунта (1–4)
    public float mountStamina = 100f;     // выносливость маунта
    public float mountFatigue;             // усталость маунта (T-332)
    public bool wagonHas;                  // есть ли повозка (T-333)
    public float wagonLoadKg;              // загрузка повозки, кг
    public int wagonWheelsBroken;          // сломано колёс повозки
    // M40 (HB16, T-350): сохранение экономики — известные цены, активные заказы, ордера, специализация
    // M40 (HB16, T-350): сохранение экономики — известные цены, активные заказы, ордера
    public List<SaveEntry> knownPrices = new List<SaveEntry>();            // PriceIntel: key=город|категория, value=цена
    public List<SaveStringList> activeOrders = new List<SaveStringList>(); // MarketOrders: записи принятых заказов
    public List<SaveStringList> playerOrders = new List<SaveStringList>(); // PlayerOrders: записи активных ордеров
    // M40 (HB18, T-360): статистика риска — нокауты, потерянное/застрахованное золото, красные зоны, streak
    public int riskKnockouts;
    public int riskGoldLost;
    public int riskGoldInsured;
    public int riskRedZoneVisits;
    public int riskBestStreak;
    // M40 (HB20, T-370): сохранение убежища — тир, модули, рабочие, склад, довольство
    public int hideoutTier;
    public List<SaveStringList> hideoutModules = new List<SaveStringList>(); // HideoutModules: записи модулей
    public List<SaveStringList> hideoutWorkers = new List<SaveStringList>(); // HideoutWorkers: записи рабочих
    public List<SaveEntry> stashTabs = new List<SaveEntry>();               // StashTabs: key=категория|предмет, value=количество
    public int hideoutSatisfaction;
    // M40 (HB22, T-380): статистика забегов подземелий
    public int dungeonRuns;
    public int dungeonWins;
    public int dungeonLosses;
    public float bestDungeonTime;
    public int bestDungeonReward;
}

/// <summary>
/// Сохранение прогресса: уровень игрока, счётчики убийств, инвентарь,
/// позиция персонажа. Три слота (save.json, save2.json, save3.json); F5/F9 —
/// быстрый слот 1, остальные — кнопками в меню паузы (ESC).
/// </summary>
public static class SaveSystem
{
    /// <summary>Текущий слот (1..3): F5/F9 и автосейв всегда пишут в первый.</summary>
    public static int Slot { get; private set; } = 1;

    public static string FilePath => PathFor(Slot);

    public static string PathFor(int slot) =>
        Path.Combine(Application.persistentDataPath, slot <= 1 ? "save.json" : $"save{slot}.json");

    /// <summary>Есть ли сохранение в слоте (для кнопок меню).</summary>
    public static bool Exists(int slot) => File.Exists(PathFor(slot));

    /// <summary>Удалить сохранение — «Новая игра».</summary>
    public static void Delete()
    {
        try { if (File.Exists(FilePath)) File.Delete(FilePath); }
        catch (Exception e) { Debug.Log("Save delete failed: " + e.Message); }
    }

    /// <summary>Сохранить в конкретный слот (меню паузы).</summary>
    public static void SaveTo(int slot)
    {
        Slot = Mathf.Clamp(slot, 1, 3);
        Save();
    }

    /// <summary>Загрузить конкретный слот (меню паузы).</summary>
    public static bool LoadFrom(int slot)
    {
        Slot = Mathf.Clamp(slot, 1, 3);
        return Load();
    }

    public static void Save()
    {
        var data = new SaveData
        {
            playerLevel = GameProgress.PlayerLevel,
            playerXp = GameProgress.Xp,
            banditsKilled = GameProgress.BanditsKilled,
            wolfKills = Wolf.KillCount,
            robotsKilled = GameProgress.RobotsKilled,
            bossKilled = GameProgress.BossKilled,
            items = new List<SaveEntry>(),
            statLevels = Stats.LevelSnapshot(),
            statXp = Stats.XpSnapshot(),
            weaponId = Equipment.WeaponId,
            armorId = Equipment.ArmorId,
            wounds = Wounds.ToSave(),
            hunger = Hunger.Value,
            wear = Equipment.WearSnapshot(),
            days = AdventureStats.Days,
            travelled = AdventureStats.Travelled,
            playtime = AdventureStats.Playtime,
            tutorialMask = Tutorial.Mask, // M28: прогресс обучения
            weaponMastery = WeaponMastery.Snapshot(),
            armorMastery = ArmorMastery.Snapshot(),
            craftMastery = CraftMastery.Snapshot(),
            destinyNodes = DestinyBoard.ExportNodes(),
            itemQuality = Equipment.QualitySnapshot(),
            maxZoneTier = AdventureStats.MaxTier,
            zoneVisits = AdventureStats.ZoneVisitsSnapshot(),
            // M40 (T-340): маунт, груз и повозка
            mountHas = MountCarry.HasMount,
            mountTier = MountCarry.Tier,
            mountStamina = MountCarry.Stamina,
            mountFatigue = MountTiers.Fatigue,
            wagonHas = WagonTransport.HasWagon,
            wagonLoadKg = WagonTransport.WagonLoadKg,
            wagonWheelsBroken = WagonTransport.WheelsBroken,
            // M40 (T-350): экономика — известные цены, активные заказы, ордера
            knownPrices = PriceIntel.Snapshot(),
            activeOrders = MarketOrders.SnapshotActive(),
            playerOrders = PlayerOrders.SnapshotActive(),
            // M40 (T-360): статистика риска
            riskKnockouts = AdventureStats.Knockouts,
            riskGoldLost = AdventureStats.GoldLostToRisk,
            riskGoldInsured = AdventureStats.GoldInsured,
            riskRedZoneVisits = AdventureStats.RedZoneVisits,
            riskBestStreak = AdventureStats.BestRiskStreak,
            // M40 (T-370): убежище
            hideoutTier = HideoutTiers.CurrentTier,
            hideoutModules = HideoutModules.SnapshotActive(),
            hideoutWorkers = HideoutWorkers.SnapshotActive(),
            stashTabs = StashTabs.Snapshot(),
            hideoutSatisfaction = HideoutUpkeep.Satisfaction,
            // M40 (T-380): статистика забегов
            dungeonRuns = AdventureStats.DungeonRuns,
            dungeonWins = AdventureStats.DungeonWins,
            dungeonLosses = AdventureStats.DungeonLosses,
            bestDungeonTime = AdventureStats.BestDungeonTime,
            bestDungeonReward = AdventureStats.BestDungeonReward
        };
        foreach (var kv in Inventory.Entries)
            data.items.Add(new SaveEntry { key = kv.Key, value = kv.Value });
        data.quests = QuestLog.ToSave();
        data.kills = new List<SaveKillRecord>(KillRegistry.Records); // D-04 (Agent B)
        data.reputation = Reputation.ToSave(); // Agent B
        data.morale = Morale.ToSave(); // T-013: мораль фракций
        if (QuestSystem.Instance != null)
            data.chainStages = QuestSystem.Instance.GetChainStages(); // Agent B
        data.ruins = RuinLoot.ToSave(); // Agent B: разграбленные руины не воскрешаются
        foreach (var id in Equipment.OwnedWeapons) data.ownedWeapons.Add(id);
        foreach (var id in Equipment.OwnedArmors) data.ownedArmors.Add(id);

        // Наёмники (B-12): уровень и место, чтобы отряд не пропадал после F9
        foreach (var c in Companion.Companions)
            if (c != null && !c.IsDead)
                data.companions.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0}|{1:0.00}|{2:0.00}", c.Level, c.transform.position.x, c.transform.position.z));

        var p = GameObject.Find("Player");
        if (p != null)
            data.playerPos = new[] { p.transform.position.x, p.transform.position.y, p.transform.position.z };

        try { File.WriteAllText(FilePath, JsonUtility.ToJson(data)); }
        catch (Exception e) { Debug.Log("Save failed: " + e.Message); }
    }

    public static bool Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return false;
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            if (data == null) return false;

            GameProgress.PlayerLevel = data.playerLevel;
            if (GameProgress.PlayerLevel < 1) GameProgress.PlayerLevel = 1;
            GameProgress.Xp = data.playerXp; // M30: очки опыта (старые сейвы — 0)
            if (GameProgress.Xp < 0) GameProgress.Xp = 0;
            GameProgress.BanditsKilled = data.banditsKilled;
            Wolf.KillCount = data.wolfKills;
            GameProgress.RobotsKilled = data.robotsKilled;
            GameProgress.BossKilled = data.bossKilled;
            Inventory.Load(data.items);
            QuestLog.Load(data.quests);
            KillRegistry.Load(data.kills); // D-04: тихо удалить ранее убитых врагов (Agent B)
            Reputation.Load(data.reputation); // Agent B
            Morale.Load(data.morale); // T-013: мораль фракций
            if (QuestSystem.Instance != null)
                QuestSystem.Instance.LoadChainStages(data.chainStages); // Agent B
            RuinLoot.Load(data.ruins); // Agent B

            Stats.Restore(data.statLevels, data.statXp);
            Equipment.Restore(data.weaponId, data.armorId, data.ownedWeapons, data.ownedArmors);
            Wounds.Load(data.wounds);
            Hunger.Restore(data.hunger);
            Tutorial.LoadMask(data.tutorialMask); // M28: прогресс обучения
            Equipment.RestoreWear(data.wear);
            // M40 (T-310): мастерство и узлы Destiny Board
            WeaponMastery.Restore(data.weaponMastery);
            ArmorMastery.Restore(data.armorMastery);
            CraftMastery.Restore(data.craftMastery);
            DestinyBoard.ImportNodes(data.destinyNodes);
            Equipment.RestoreQuality(data.itemQuality);
            AdventureStats.RestoreZones(data.maxZoneTier, data.zoneVisits);
            // M40 (T-340): маунт, груз и повозка
            MountCarry.SetHasMount(data.mountHas);
            MountCarry.SetTier(data.mountTier);
            MountCarry.SetStamina(data.mountStamina);
            MountTiers.RestoreFatigue(data.mountFatigue);
            WagonTransport.RestoreState(data.wagonHas, data.wagonLoadKg, data.wagonWheelsBroken);
            // M40 (T-350): экономика — известные цены, активные заказы, ордера
            PriceIntel.Restore(data.knownPrices);
            MarketOrders.RestoreActive(data.activeOrders);
            PlayerOrders.RestoreActive(data.playerOrders);
            // M40 (T-360): статистика риска
            AdventureStats.RestoreRiskStats(data.riskKnockouts, data.riskGoldLost, data.riskGoldInsured, data.riskRedZoneVisits, data.riskBestStreak);
            // M40 (T-370): убежище — тир, модули, рабочие, склад, довольство
            HideoutTiers.SetTier(data.hideoutTier);
            HideoutModules.RestoreActive(data.hideoutModules);
            HideoutWorkers.RestoreActive(data.hideoutWorkers);
            StashTabs.Restore(data.stashTabs);
            HideoutUpkeep.SetSatisfaction(data.hideoutSatisfaction);
            // M40 (T-380): статистика забегов
            AdventureStats.RestoreDungeonStats(data.dungeonRuns, data.dungeonWins, data.dungeonLosses, data.bestDungeonTime, data.bestDungeonReward);

            var p = GameObject.Find("Player");
            if (p != null && data.playerPos != null && data.playerPos.Length == 3)
                p.transform.position = new Vector3(data.playerPos[0], data.playerPos[1], data.playerPos[2]);

            AdventureStats.Restore(data.days, data.travelled, data.playtime,
                                   p != null ? p.transform.position : Vector3.zero);

            // Максимум здоровья вырос вместе со статами — начинаем с полным
            var combat = p != null ? p.GetComponent<SwordCombat>() : null;
            if (combat != null) combat.RefillHealth();

            RestoreCompanions(data.companions);

            return true;
        }
        catch (Exception e)
        {
            Debug.Log("Load failed: " + e.Message);
            return false;
        }
    }

    /// <summary>
    /// Наёмники из сохранения (B-12): уровень и место. Создаём нейтрального Bandit
    /// и делаем его спутником — так отряд переживает F9, как и в Kenshi.
    /// </summary>
    private static void RestoreCompanions(List<string> saved)
    {
        if (saved == null || saved.Count == 0) return;

        var world = WorldGenerator.Instance;
        var player = GameObject.Find("Player");
        if (world == null || player == null) return;

        foreach (var record in saved)
        {
            if (string.IsNullOrEmpty(record)) continue;
            string[] parts = record.Split('|');
            if (parts.Length < 3) continue;

            int level;
            float x, z;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (!int.TryParse(parts[0], out level)) level = 1;
            if (!float.TryParse(parts[1].Replace(',', '.'), System.Globalization.NumberStyles.Float, inv, out x))
                x = player.transform.position.x;
            if (!float.TryParse(parts[2].Replace(',', '.'), System.Globalization.NumberStyles.Float, inv, out z))
                z = player.transform.position.z;

            var go = new GameObject("Companion");
            go.transform.position = new Vector3(x, world.GetHeight(x, z), z);

            Bandit.ForceNextFaction(Faction.Neutral);
            Bandit.ForceNextLevel(Mathf.Clamp(level, 1, 15));
            var bandit = go.AddComponent<Bandit>();
            bandit.SetHostile(false);
            bandit.SetCompanion(true);
        }

        Debug.Log($"[Save] наёмников восстановлено: {Companion.AliveCount}");
    }
}