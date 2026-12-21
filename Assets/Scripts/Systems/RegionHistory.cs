using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-028: Процедурная история региона (Dwarf Fortress). При генерации мира создаются
/// названия мест, легенды и старые битвы. Они отражаются в описаниях POI и слухах.
/// Примеры: «Поле Костей — здесь в 1200 году пала армия Песчаных», «Легенда о Ржавом
/// Клинке — меч, проклятый предателем».
/// </summary>
public static class RegionHistory
{
    private class Legend
    {
        public string Name;
        public string Description;
        public Vector2 Location;

        public Legend(string name, string description, Vector2 location)
        {
            Name = name;
            Description = description;
            Location = location;
        }
    }

    private static readonly List<Legend> _legends = new List<Legend>();

    // Шаблоны названий и описаний
    private static readonly string[] NamePrefixes = { "Поле", "Урочище", "Перевал", "Ущелье", "Грибница", "Каньон" };
    private static readonly string[] NameRoots = { "Костей", "Теней", "Забытых", "Кровавой битвы", "Старого клинка", "Пепла" };
    private static readonly string[] LegendTemplates =
    {
        "Здесь в {year} году пала армия {faction}. кости до сих пор белы.",
        "Легенда гласит: здесь buried сокровище {item}, охраняемое духами {faction}.",
        "Старые свитки упоминают {place} как место силы {faction}.",
        "В {year} году здесь прошла великая битва между {faction1} и {faction2}."
    };

    private static readonly string[] Factions = { "Песчаных", "Болотных", "Каменных", "Пепельных", "Соляных" };
    private static readonly string[] Items = { "Ржавый Клинок", "Корона king-ля", "Амулет теней", "Книга мёртвых" };

    /// <summary>Сгенерировать легенды региона при старте новой игры.</summary>
    public static void GenerateForNewGame()
    {
        _legends.Clear();

        // 5–10 легенд в случайных точках мира (в радиусе 500 м от старта)
        int count = Random.Range(5, 11);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(100f, 500f);
            Vector2 loc = new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            string prefix = NamePrefixes[Random.Range(0, NamePrefixes.Length)];
            string root = NameRoots[Random.Range(0, NameRoots.Length)];
            string name = $"{prefix} {root}";

            string template = LegendTemplates[Random.Range(0, LegendTemplates.Length)];
            string desc = template
                .Replace("{year}", Random.Range(800, 1500).ToString())
                .Replace("{faction}", Factions[Random.Range(0, Factions.Length)])
                .Replace("{faction1}", Factions[Random.Range(0, Factions.Length)])
                .Replace("{faction2}", Factions[Random.Range(0, Factions.Length)])
                .Replace("{item}", Items[Random.Range(0, Items.Length)])
                .Replace("{place}", name)
                .Replace("buried", Random.value < 0.5f ? "закопано" : "скрыто");

            _legends.Add(new Legend(name, desc, loc));
        }

        Debug.Log($"[RegionHistory] сгенерировано легенд: {_legends.Count}");
    }

    /// <summary>Получить случайную легенду в радиусе distFrom от точки.</summary>
    public static string RandomLegendNear(Vector2 point, float distFrom)
    {
        if (_legends.Count == 0) return "";

        // Ищем легенды в радиусе
        var candidates = new List<Legend>();
        foreach (var leg in _legends)
        {
            float d = Vector2.Distance(point, leg.Location);
            if (d <= distFrom) candidates.Add(leg);
        }

        if (candidates.Count == 0)
        {
            // Нет рядом — берём любую
            return _legends[Random.Range(0, _legends.Count)].Description;
        }

        return candidates[Random.Range(0, candidates.Count)].Description;
    }

    /// <summary>Сброс при новой игре (генерация уже в GenerateForNewGame).</summary>
    public static void ResetForNewGame() => _legends.Clear();
}