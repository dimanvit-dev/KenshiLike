using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-068: Сводка отряда и ресурсов (Starsector). Экран показывает запасы, травмы,
/// снаряжение, цены и активные маршруты в одном месте. Упрощённо: статический класс
/// собирает данные для UI-экрана (открывается по клавише, если будет свободна):
/// — запасы: еда, бинты, железо, ткань, верёвка, контрабанда;
/// — отряд: количество спутников, их роли/черты/приказы, HP;
/// — репутация: Нейтралы, Dustmen, Shek, Hivers;
/// — цены: средняя цена еды/железа у торговцев (если доступны);
/// — маршруты: активные экспедиции (T-044), караваны (если есть).
/// </summary>
public static class SquadSummary
{
    /// <summary>Структура данных для экрана сводки.</summary>
    public class Data
    {
        public int Food;
        public int Bandages;
        public int Iron;
        public int Cloth;
        public int Rope;
        public int Contraband;
        public int Companions;
        public List<string> CompanionInfo = new List<string>();
        public Dictionary<Faction, int> Reputation = new Dictionary<Faction, int>();
        public int ActiveExpeditions;
        public string Notes = "";
    }

    /// <summary>Собрать данные сводки (вызывается из UI-экрана).</summary>
    public static Data Collect()
    {
        var data = new Data();

        // Запасы
        data.Food = Inventory.Get("еда");
        data.Bandages = Inventory.Get(Healing.BandageItem);
        data.Iron = Inventory.Get("железо");
        data.Cloth = Inventory.Get("ткань");
        data.Rope = Inventory.Get("верёвка");
        data.Contraband = Inventory.Get(Contraband.ItemName);

        // Отряд
        data.Companions = Companion.AliveCount;
        foreach (var c in Companion.Companions)
        {
            if (c == null || c.IsDead) continue;
            string role = c.Role.ToString();
            string trait = Bandit.TraitRus(c.Trait);
            string order = Bandit.OrderRus(c.Order);
            data.CompanionInfo.Add($"спутник: {role}, {trait}, приказ {order}, HP {c.Health:0}");
        }

        // Репутация
        data.Reputation[Faction.Neutral] = Reputation.Get(Faction.Neutral);
        data.Reputation[Faction.Dustmen] = Reputation.Get(Faction.Dustmen);
        data.Reputation[Faction.Shek] = Reputation.Get(Faction.Shek);
        data.Reputation[Faction.Hivers] = Reputation.Get(Faction.Hivers);

        // Маршруты (упрощённо: счётчик экспедиций T-044)
        data.ActiveExpeditions = Expedition.ActiveCount;

        data.Notes = "T-068: сводка отряда и ресурсов";
        return data;
    }
}