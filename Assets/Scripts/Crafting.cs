using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Крафтинг: рецепты оружия, брони и расходников из добычи пустоши.
/// Материалы: железо (роботы руин), шкура волка (волки), ткань и верёвка (торговцы).
/// Высшие рецепты требуют уровня игрока. Созданное оружие и броня попадают в рюкзак
/// (Tab — экипировать), расходники — в инвентарь.
/// </summary>
public static class Crafting
{
    public enum ResultKind { Weapon, Armor, Item }

    /// <summary>T-059: сколько предметов создано (цепочка отшельников).</summary>
    public static int CraftCount;

    public class Ingredient
    {
        public readonly string Item;
        public readonly int Count;

        public Ingredient(string item, int count)
        {
            Item = item;
            Count = count;
        }
    }

    public class Recipe
    {
        public string Id;
        public string Name;
        public string Description;
        public int MinLevel;
        public Ingredient[] Ingredients;
        public ResultKind Kind;
        public string ResultId;
        public int ResultCount = 1;
        public CraftingStationKind Station = CraftingStationKind.Anvil;   // где крафтится
    }

    /// <summary>Все рецепты. Порядок — от простого к сложному (так удобнее листать).</summary>
    private static readonly Recipe[] BaseAll =
    {
        new Recipe
        {
            Id = "bandage", Name = "Бинт ×2", Description = "Полосы чистой ткани для перевязки (H).",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("ткань", 1), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Item, ResultId = Healing.BandageItem, ResultCount = 2
        },
        new Recipe
        {
            Id = "staff", Name = "Посох странника", Description = "Длинное древко с обмоткой: дальний удар, скромный урон.",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("верёвка", 2), new Ingredient("ткань", 1) },
            Kind = ResultKind.Weapon, ResultId = "staff"
        },
        new Recipe
        {
            Id = "sickle", Name = "Серп", Description = "Быстрое оружие для ближнего боя: малый урон, короткая задержка.",
            MinLevel = 1,
            Ingredients = new[] { new Ingredient("железо", 2), new Ingredient("ткань", 1) },
            Kind = ResultKind.Weapon, ResultId = "sickle"
        },
        new Recipe
        {
            Id = "leather", Name = "Кожаная броня", Description = "Выделанные шкуры: лёгкая защита без потери скорости.",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("шкура волка", 3), new Ingredient("ткань", 2), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Armor, ResultId = "leather"
        },
        new Recipe
        {
            Id = "padded", Name = "Стёганка", Description = "Прошитая ткань с шерстью: лёгкая защита, почти не сковывает.",
            MinLevel = 2, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("ткань", 4), new Ingredient("шкура волка", 1), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Armor, ResultId = "padded"
        },
        new Recipe
        {
            Id = "katana", Name = "Катана", Description = "Кованый клинок: надёжный баланс урона и скорости.",
            MinLevel = 2,
            Ingredients = new[] { new Ingredient("железо", 5), new Ingredient("ткань", 1), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Weapon, ResultId = "katana"
        },
        new Recipe
        {
            Id = "wakizashi", Name = "Вакидзаси", Description = "Короткий клинок: частые удары, малая дальность.",
            MinLevel = 2,
            Ingredients = new[] { new Ingredient("железо", 3), new Ingredient("ткань", 1) },
            Kind = ResultKind.Weapon, ResultId = "wakizashi"
        },
        new Recipe
        {
            Id = "spear", Name = "Копьё", Description = "Древко с наконечником: достаёт дальше меча.",
            MinLevel = 3,
            Ingredients = new[] { new Ingredient("железо", 4), new Ingredient("верёвка", 2) },
            Kind = ResultKind.Weapon, ResultId = "spear"
        },
        new Recipe
        {
            Id = "chain", Name = "Кольчуга", Description = "Плетёные кольца: заметно гасит урон.",
            MinLevel = 4,
            Ingredients = new[] { new Ingredient("железо", 5), new Ingredient("ткань", 2) },
            Kind = ResultKind.Armor, ResultId = "chain"
        },
        new Recipe
        {
            Id = "scale", Name = "Чешуйчатая броня", Description = "Железные пластины поверх кожи: тяжелее, но крепче.",
            MinLevel = 6,
            Ingredients = new[] { new Ingredient("железо", 7), new Ingredient("ткань", 3), new Ingredient("верёвка", 2) },
            Kind = ResultKind.Armor, ResultId = "scale"
        },
        new Recipe
        {
            Id = "lacquer", Name = "Лакированная броня", Description = "Проклёпанные пластины: хорошая защита для опытного бойца.",
            MinLevel = 8,
            Ingredients = new[] { new Ingredient("железо", 9), new Ingredient("ткань", 4), new Ingredient("шкура волка", 2) },
            Kind = ResultKind.Armor, ResultId = "lacquer"
        },
        new Recipe
        {
            Id = "hammer", Name = "Кувалда", Description = "Тяжёлый молот кузнеца: редкий, но сокрушительный удар.",
            MinLevel = 9,
            Ingredients = new[] { new Ingredient("железо", 10), new Ingredient("ткань", 1), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Weapon, ResultId = "hammer"
        },
        new Recipe
        {
            Id = "naginata", Name = "Нагината", Description = "Длинное древко с тяжёлым клинком: самый дальний и сильный удар.",
            MinLevel = 10,
            Ingredients = new[] { new Ingredient("железо", 8), new Ingredient("ткань", 2), new Ingredient("верёвка", 2) },
            Kind = ResultKind.Weapon, ResultId = "naginata"
        },
        new Recipe
        {
            Id = "plate", Name = "Самурайские латы", Description = "Многослойная броня мастера: лучшая защита в пустоши.",
            MinLevel = 12,
            Ingredients = new[] { new Ingredient("железо", 12), new Ingredient("ткань", 5), new Ingredient("шкура волка", 3) },
            Kind = ResultKind.Armor, ResultId = "plate"
        },
        // T-025: переработка ресурсов на стоянке
        new Recipe
        {
            Id = "tanned_leather", Name = "Кожа (материал)", Description = "Выделанная шкура: материал для дорогой брони.",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("шкура волка", 3) },
            Kind = ResultKind.Item, ResultId = "кожа", ResultCount = 1
        },
        new Recipe
        {
            Id = "iron_plate", Name = "Железная пластина (материал)", Description = "Сплющенное железо: основа для тяжёлой брони.",
            MinLevel = 3,
            Ingredients = new[] { new Ingredient("железо", 2) },
            Kind = ResultKind.Item, ResultId = "железная пластина", ResultCount = 1
        },
        // T-050: бытовая импровизация — подручные предметы
        new Recipe
        {
            Id = "torch", Name = "Факел", Description = "Промаслённая тряпка на палке: свет ночью, но привлекает врагов.",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("ткань", 1), new Ingredient("верёвка", 1) },
            Kind = ResultKind.Item, ResultId = "факел", ResultCount = 1
        },
        new Recipe
        {
            Id = "firestarter", Name = "Растопка", Description = "Сухая.traska и смола: розжиг костра без искр.",
            MinLevel = 1, Station = CraftingStationKind.Workbench,
            Ingredients = new[] { new Ingredient("ткань", 2) },
            Kind = ResultKind.Item, ResultId = "растопка", ResultCount = 1
        },
    };

    private static Recipe[] _allCache;
    public static Recipe[] All => _allCache ?? (_allCache = BuildAll());
    private static Recipe[] BuildAll()
    {
        var list = new List<Recipe>(BaseAll);
        list.AddRange(TieredRecipes);
        return list.ToArray();
    }

    /// <summary>T-327: рецепты T1–T4 из переработанных материалов (слитки/доски/кожа/ткань).</summary>
    public static readonly Recipe[] TieredRecipes =
    {
        new Recipe { Id="t1_katana", Name="Катана (T1)", Description="Клинок из слитков T1 и доски.", MinLevel=1, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T1",2), new Ingredient("доска T1",1) }, Kind=ResultKind.Weapon, ResultId="katana" },
        new Recipe { Id="t1_leather", Name="Кожаная броня (T1)", Description="Выделанные полосы кожи T1.", MinLevel=1, Station=CraftingStationKind.Workbench,
            Ingredients=new[]{ new Ingredient("кожаная полоса T1",2), new Ingredient("ткань T1",1) }, Kind=ResultKind.Armor, ResultId="leather" },
        new Recipe { Id="t2_spear", Name="Копьё (T2)", Description="Копьё из слитков T2.", MinLevel=2, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T2",3), new Ingredient("доска T2",1) }, Kind=ResultKind.Weapon, ResultId="spear" },
        new Recipe { Id="t2_chain", Name="Кольчуга (T2)", Description="Кольчуга из слитков T2 и ткани.", MinLevel=2, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T2",3), new Ingredient("ткань T1",1) }, Kind=ResultKind.Armor, ResultId="chain" },
        new Recipe { Id="t3_scale", Name="Чешуйчатая броня (T3)", Description="Чешуя из слитков T3 и кожи.", MinLevel=3, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T3",4), new Ingredient("кожаная полоса T2",2) }, Kind=ResultKind.Armor, ResultId="scale" },
        new Recipe { Id="t3_naginata", Name="Нагината (T3)", Description="Нагината из слитков T3 и доски.", MinLevel=3, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T3",4), new Ingredient("доска T3",1) }, Kind=ResultKind.Weapon, ResultId="naginata" },
        new Recipe { Id="t4_plate", Name="Самурайские латы (T4)", Description="Латы из слитков T4 и ткани.", MinLevel=4, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T4",5), new Ingredient("ткань T2",2) }, Kind=ResultKind.Armor, ResultId="plate" },
        new Recipe { Id="t4_hammer", Name="Кувалда (T4)", Description="Кувалда из слитков T4 и доски.", MinLevel=4, Station=CraftingStationKind.Anvil,
            Ingredients=new[]{ new Ingredient("слиток T4",4), new Ingredient("доска T2",2) }, Kind=ResultKind.Weapon, ResultId="hammer" },
    };

    /// <summary>Имя результата для интерфейса и уведомлений.</summary>
    public static string ResultName(Recipe r)
    {
        switch (r.Kind)
        {
            case ResultKind.Weapon: return Equipment.WeaponName(r.ResultId);
            case ResultKind.Armor: return Equipment.ArmorName(r.ResultId);
            default: return r.ResultCount > 1 ? $"{r.ResultId} ×{r.ResultCount}" : r.ResultId;
        }
    }

    /// <summary>Ключ иконки результата (id каталога или название предмета).</summary>
    public static string ResultIconKey(Recipe r) => r.ResultId;

    /// <summary>Уже есть в рюкзаке (для снаряжения; расходники можно крафтить сколько угодно).</summary>
    public static bool IsOwned(Recipe r)
    {
        if (r.Kind == ResultKind.Weapon)
            foreach (var id in Equipment.OwnedWeapons) if (id == r.ResultId) return true;
        if (r.Kind == ResultKind.Armor)
            foreach (var id in Equipment.OwnedArmors) if (id == r.ResultId) return true;
        return false;
    }

    /// <summary>Можно ли создать рецепт рядом со станцией; reason — что мешает (для подсказки).</summary>
    public static bool CanCraft(Recipe r, CraftingStation station, out string reason)
    {
        if (station == null)
        {
            reason = "нужен верстак или наковальня рядом";
            return false;
        }
        if (station.Kind != r.Station)
        {
            reason = r.Station == CraftingStationKind.Anvil ? "нужна наковальня" : "нужен верстак";
            return false;
        }
        if (GameProgress.PlayerLevel < r.MinLevel)
        {
            reason = $"нужен уровень {r.MinLevel}";
            return false;
        }
        if (r.Kind != ResultKind.Item && IsOwned(r))
        {
            reason = "уже есть в рюкзаке";
            return false;
        }
        foreach (var ing in r.Ingredients)
        {
            int have = Inventory.Get(ing.Item);
            if (have < ing.Count)
            {
                reason = $"не хватает: {ing.Item} ×{ing.Count - have}";
                return false;
            }
        }
        reason = "";
        return true;
    }

    /// <summary>Создать предмет: списать материалы, выдать результат. false — не хватило условий.</summary>
    public static bool Craft(Recipe r, CraftingStation station)
    {
        if (!CanCraft(r, station, out string reason))
        {
            ControlsHint.Notice($"Нельзя создать «{r.Name}»: {reason}");
            return false;
        }

        CraftCount++; // T-059: цепочка отшельников

        // T-303/T-308: опыт ветки ремесла и шанс сэкономить материал
        // T-323 (HB12): молот добавляет свой бонус к шансу экономии
        string craftBranch = CraftMastery.BranchForRecipe(r);
        CraftMastery.AddXp(craftBranch, 18f + r.MinLevel * 4f);
        float saveChance = CraftMastery.MaterialSaveChance(craftBranch) + Tools.BonusChance(Tools.Kind.Hammer);
        int savedIdx = -1;
        if (r.Ingredients != null && r.Ingredients.Length > 0 && Random.value < saveChance)
            savedIdx = Random.Range(0, r.Ingredients.Length);
        Tools.Use(Tools.Kind.Hammer); // T-323: износ молота от работы
        for (int i = 0; i < r.Ingredients.Length; i++)
        {
            int take = r.Ingredients[i].Count;
            if (i == savedIdx && take > 0) take--;
            if (take > 0) Inventory.Remove(r.Ingredients[i].Item, take);
        }
        if (savedIdx >= 0)
            Debug.Log($"[Craft] мастерство {CraftMastery.BranchName(craftBranch)}: сэкономлен материал ({r.Ingredients[savedIdx].Item})");

        switch (r.Kind)
        {
            case ResultKind.Weapon:
                Equipment.UnlockWeapon(r.ResultId);
                ControlsHint.Notice($"Создано: {ResultName(r)} (Tab — экипировать)");
                break;
            case ResultKind.Armor:
                Equipment.UnlockArmor(r.ResultId);
                ControlsHint.Notice($"Создано: {ResultName(r)} (Tab — надеть)");
                break;
            default:
                Inventory.Add(r.ResultId, r.ResultCount, false);
                ControlsHint.Notice($"Создано: {ResultName(r)}");
                break;
        }

        // Звон молотка о наковальню
        var player = GameObject.Find("Player");
        if (player != null)
            GameAudio.PlayAt(player.transform.position + Vector3.up, GameAudio.Craft, 0.45f, 1f);

        Debug.Log($"[Craft] {r.Id}: создано «{ResultName(r)}»");
        return true;
    }
}
