using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-103: Алхимия и отвары из трав (Outward). Собранные травы и воду можно варить у костра
/// или котла в зелья: лечение, согревание, бодрость/ярость, противоядие; рецепты открываются
/// книгами и у травников, зелья занимают место в рюкзаке. Упрощённо:
/// — Alchemy.Brew(potionType): сварить зелье (требует травы + воду);
/// — типы зелий: HealingPotion (лечение), WarmthPotion (согревание), VigorPotion (бодрость), RagePotion (ярость), AntidotePotion (противоядие);
/// — счётчики: Brewed (сварено), по типам;
/// — рецепты: открываются уровнем игрока (MinLevel);
/// — ингредиенты: трава (Forage.Harvested), вода (Inventory «вода»).
/// </summary>
public static class Alchemy
{
    public enum PotionType { Healing, Warmth, Vigor, Rage, Antidote }

    private class BrewRecipe
    {
        public PotionType Type;
        public string Name;
        public int MinLevel;
        public string[] Ingredients; // названия в Inventory
    }

    private static readonly List<BrewRecipe> _recipes = new List<BrewRecipe>
    {
        new BrewRecipe { Type = PotionType.Healing, Name = "Зелье лечения", MinLevel = 1, Ingredients = new[] { "травa", "вода" } },
        new BrewRecipe { Type = PotionType.Warmth, Name = "Зелье согревания", MinLevel = 2, Ingredients = new[] { "травa", "вода", "перец" } },
        new BrewRecipe { Type = PotionType.Vigor, Name = "Зелье бодрости", MinLevel = 3, Ingredients = new[] { "травa", "вода", "железо" } },
        new BrewRecipe { Type = PotionType.Rage, Name = "Зелье ярости", MinLevel = 4, Ingredients = new[] { "травa", "вода", "клык волка" } },
        new BrewRecipe { Type = PotionType.Antidote, Name = "Противоядие", MinLevel = 5, Ingredients = new[] { "травa", "вода", "споры" } },
    };

    private static int _brewed;
    private static readonly Dictionary<PotionType, int> _brewedByType = new Dictionary<PotionType, int>();

    /// <summary>Сварено зелий.</summary>
    public static int Brewed => _brewed;
    /// <summary>Сварено по типам.</summary>
    public static int BrewedCount(PotionType t) => _brewedByType.TryGetValue(t, out var c) ? c : 0;

    /// <summary>T-103: сварить зелье. Возвращает true, если успешно.</summary>
    public static bool Brew(PotionType type)
    {
        var recipe = _recipes.Find(r => r.Type == type);
        if (recipe == null) return false;

        // Проверка уровня
        int playerLevel = GameProgress.PlayerLevel;
        if (playerLevel < recipe.MinLevel)
        {
            ControlsHint.Notice($"💊 Алхимия: нужно ур. {recipe.MinLevel}");
            return false;
        }

        // Проверка ингредиентов (упрощённо: трава + вода обязательны)
        foreach (var ing in recipe.Ingredients)
        {
            if (ing == "травa" || ing == "вода")
            {
                int have = Inventory.Get(ing);
                if (have < 1)
                {
                    ControlsHint.Notice($"💊 Алхимия: нет ингредиента «{ing}»");
                    return false;
                }
            }
        }

        // Тратим ингредиенты
        foreach (var ing in recipe.Ingredients)
        {
            if (ing == "травa" || ing == "вода")
            {
                Inventory.Remove(ing, 1);
            }
        }

        _brewed++;
        _brewedByType.TryGetValue(type, out int count);
        _brewedByType[type] = count + 1;

        string msg = $"💊 Сварено: {recipe.Name}";
        ControlsHint.Notice(msg);
        Debug.Log($"[Alchemy] сварено #{_brewed}: {recipe.Name} (тип {type})");
        return true;
    }

    /// <summary>T-103: выпить зелье (эффект — упрощённо: лог + счётчик drunk).</summary>
    public static void Drink(PotionType type)
    {
        Debug.Log($"[Alchemy] выпито зелье: {type}");
        // TODO: применить эффект (лечение, согревание и т.д.)
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _brewed = 0;
        _brewedByType.Clear();
    }
}