using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-084: Доска слухов о главарях (Shadow of Mordor / War). Экран с известными лидерами,
/// их связями, слабостями и местом в иерархии. Упрощённо: статическая доска собирает данные:
/// — немезиды (T-077 Nemesis): имя, ранг, поражения от героя;
/// — стили главарей (T-082 ChiefStyles): щит/яд/парные клинки/двуруки/цитель;
/// — иерархия (T-079 CampHierarchy): счётчики убитых вожакów/капитанов/рядовых;
/// — слухи информаторов (T-080 Informants): последняя информация о лагере;
/// — предательства (T-081 Betrayal): реестр предателей/мстителей.
/// </summary>
public static class ChiefBoard
{
    public class ChiefEntry
    {
        public string Name;
        public int Rank;          // ранг немезиды (0 — неизвестен)
        public int Defeats;       // поражений от героя
        public string Style;      // стиль главаря (щит/яд/...)
        public string Weakness;   // слабость (читается из стиля)
        public string Notes;      // слухи/заметки

        public ChiefEntry(string name) { Name = name; Rank = 0; Defeats = 0; Style = "?"; Weakness = "?"; Notes = ""; }
    }

    private static readonly Dictionary<string, ChiefEntry> _entries = new Dictionary<string, ChiefEntry>();

    /// <summary>Все записи доски (для экрана/тестов).</summary>
    public static IReadOnlyDictionary<string, ChiefEntry> Entries => _entries;

    /// <summary>Т-084: добавить/обновить запись о главаре.</summary>
    public static void Note(string name, int rank, int defeats, string style, string weakness, string notes)
    {
        if (string.IsNullOrEmpty(name)) return;
        _entries[name] = new ChiefEntry(name) { Rank = rank, Defeats = defeats, Style = style, Weakness = weakness, Notes = notes };
    }

    /// <summary>Т-084: слабость стиля (для доски).</summary>
    public static string WeaknessOf(ChiefStyles.Style style)
    {
        switch (style)
        {
            case ChiefStyles.Style.Shield: return "уязвим к дробящему урону";
            case ChiefStyles.Style.Poison: return "нужны бинты (лечение яда)";
            case ChiefStyles.Style.DualBlades: return "берёт скоростью — парирование";
            case ChiefStyles.Style.TwinGuns: return "близкий бой";
            case ChiefStyles.Style.Healer: return "разорвать связку — убить первым";
            default: return "?";
        }
    }

    /// <summary>Собрать доску из всех источников (вызывается экраном/тестом).</summary>
    public static void Collect()
    {
        // Немезиды (T-077)
        foreach (var rec in Nemesis.Records)
        {
            Note(rec.Name, rec.Rank, rec.Defeats, "?", "?", $"ранг {rec.Rank}, поражений {rec.Defeats}");
        }

        // Счётчики иерархии (T-079) — как одна запись
        if (CampHierarchy.ChieftainsKilled + CampHierarchy.CaptainsKilled + CampHierarchy.RankAndFilersKilled > 0)
        {
            Note("Иерархия лагерей", 0, 0, "?", "?",
                $"вожаков убито: {CampHierarchy.ChieftainsKilled}, капитанов: {CampHierarchy.CaptainsKilled}, рядовых: {CampHierarchy.RankAndFilersKilled}");
        }

        // Слухи информаторов (T-080)
        if (!string.IsNullOrEmpty(Informants.LastInfo))
        {
            Note("Слухи информаторов", 0, 0, "?", "?", Informants.LastInfo);
        }
    }

    /// <summary>Сброс при новой игре.</summary>
    public static void ResetForNewGame()
    {
        _entries.Clear();
    }
}