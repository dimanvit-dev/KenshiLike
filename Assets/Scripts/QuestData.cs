using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Описание квеста для системы диалогов. Хранится в JSON
/// (`persistentDataPath/quests.json`), редактируется инструментом F2 или вручную.
/// Поля намеренно простые: тип задачи, цель, награда и тексты для NPC.
/// </summary>
[Serializable]
public class QuestDef
{
    public string id = "new_quest";
    public string giver = "any";        // any / trader / citizen
    public string title = "Новое поручение";
    public string greeting = "Путник, есть работа.";
    public string offerText = "Сделай это — и я заплачу.";
    public string doneText = "Вот твоя плата. Пустошь не забывает услуг.";
    public string task = "bandit";      // bandit / wolf / item / deliver / poi
    public string itemId = "шкура волка"; // для task=item
    public string cityName = "";        // для task=deliver
    public string poiKind = "";          // для task=poi: watchtower / oasis
    public int target = 1;
    public int rewardGold = 50;
    public string rewardItem = "";
}

/// <summary>
/// База квестов: загрузка/сохранение JSON, значения по умолчанию, поиск по id.
/// Файл лежит рядом с save.json и переживает перезапуск; если его нет — создаётся
/// набор стартовых поручений, чтобы игра работала «из коробки».
/// </summary>
public static class QuestDatabase
{
    public static string FilePath => Path.Combine(Application.persistentDataPath, "quests.json");

    private static readonly List<QuestDef> _quests = new List<QuestDef>();
    private static bool _loaded;

    public static IReadOnlyList<QuestDef> All => _quests;

    [Serializable]
    private class Wrapper { public List<QuestDef> quests = new List<QuestDef>(); }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        Load();
    }

    /// <summary>Читает JSON с диска; при ошибке — значения по умолчанию.</summary>
    public static void Load()
    {
        _quests.Clear();
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var data = JsonUtility.FromJson<Wrapper>(json);
                if (data != null && data.quests != null && data.quests.Count > 0)
                {
                    _quests.AddRange(data.quests);
                    EnsureRuinsQuests();
                    return;
                }
            }
        }
        catch (Exception e)
        {
            Debug.Log("[QuestDB] ошибка чтения: " + e.Message);
        }

        _quests.AddRange(Defaults());
        Save();
    }

    public static void Save()
    {
        try
        {
            var json = JsonUtility.ToJson(new Wrapper { quests = new List<QuestDef>(_quests) }, true);
            File.WriteAllText(FilePath, json);
            Debug.Log($"[QuestDB] сохранено {_quests.Count} квестов -> {FilePath}");
        }
        catch (Exception e)
        {
            Debug.Log("[QuestDB] ошибка записи: " + e.Message);
        }
    }

    public static QuestDef Find(string id)
    {
        foreach (var q in _quests)
            if (q != null && q.id == id) return q;
        return null;
    }

    /// <summary>Добавляет новые квесты (руины, POI, главарей и пленников) в уже существующий quests.json (по id).</summary>
    private static void EnsureRuinsQuests()
    {
        bool changed = false;
        foreach (var def in Defaults())
        {
            // Добавляем квесты руин, POI, главарей и пленников, если их ещё нет
            if (def.id != "ruins_robots" && def.id != "ruins_boss" && def.id != "clear_watchtower" && def.id != "use_oasis" && def.id != "kill_chieftain" && def.id != "free_prisoners") continue;
            if (Find(def.id) != null) continue;
            _quests.Add(def);
            changed = true;
        }
        if (changed)
        {
            Save();
            Debug.Log("[QuestDB] добавлены новые поручения (руины/POI/главари/пленники)");
        }
    }

    public static void Add(QuestDef quest)
    {
        if (quest == null) return;
        // уникальный id
        string baseId = string.IsNullOrEmpty(quest.id) ? "quest" : quest.id;
        string id = baseId;
        int n = 2;
        while (Find(id) != null) id = baseId + "_" + n++;
        quest.id = id;
        _quests.Add(quest);
    }

    public static void Remove(QuestDef quest) => _quests.Remove(quest);

    /// <summary>Стартовый набор: охота, сбор и доставка.</summary>
    public static List<QuestDef> Defaults() => new List<QuestDef>
    {
        new QuestDef
        {
            id = "hunt_bandits", giver = "trader", title = "Проредить бандитов",
            greeting = "Бандиты обнаглели: лагеря растут как грибы.",
            offerText = "Убей пятерых — заплачу сотню.",
            doneText = "Хорошая работа. Вот золото.",
            task = "bandit", target = 5, rewardGold = 100
        },
        new QuestDef
        {
            id = "hunt_wolves", giver = "citizen", title = "Волки у дороги",
            greeting = "Волки задрали двух наших.",
            offerText = "Убей трёх волков, и мы вздохнём спокойно.",
            doneText = "Спасибо, путник. Держи монеты.",
            task = "wolf", target = 3, rewardGold = 60
        },
        new QuestDef
        {
            id = "bring_pelts", giver = "trader", title = "Шкуры для торговца",
            greeting = "Мне нужны шкуры — на подстилки и ремни.",
            offerText = "Принеси две волчьи шкуры.",
            doneText = "Отлично, шкуры крепкие. Получай плату.",
            task = "item", itemId = "шкура волка", target = 2, rewardGold = 40
        },
        new QuestDef
        {
            id = "deliver_letter", giver = "trader", title = "Письмо в Каменный Брод",
            greeting = "Надо передать письмо в Каменный Брод.",
            offerText = "Дойди до города и передай — тебе заплатят.",
            doneText = "Письмо дошло? Вот твоя награда.",
            task = "deliver", cityName = "Каменный Брод", target = 1, rewardGold = 80
        },
        new QuestDef
        {
            id = "ruins_robots", giver = "trader", title = "Железные стражи",
            greeting = "В заброшенных руинах ожили старые машины: караваны обходят город-призрак стороной.",
            offerText = "Уничтожь трёх роботов — заплачу за железо и за спокойный путь.",
            doneText = "Значит, машины снова спят. Держи плату.",
            task = "robot", target = 3, rewardGold = 120
        },
        new QuestDef
        {
            id = "ruins_boss", giver = "citizen", title = "Страж мёртвого города",
            greeting = "В сердце руин стоит башня, а под ней — золотой страж. Никто не вернулся.",
            offerText = "Сокруши Стража руин — и пустошь запомнит твоё имя.",
            doneText = "Страж пал? Вот это сила. Возьми всё, что собрали для тебя.",
            task = "boss", target = 1, rewardGold = 250, rewardItem = "целебное зелье"
        },
        new QuestDef
        {
            id = "clear_watchtower", giver = "trader", title = "Чистое небо",
            greeting = "Дозорная башня рядом с городом — бандиты оттуда стреляют по караванам.",
            offerText = "Зачисти башню в 40 м от героя — заплачу 120 золота и +4 репутации Нейтралов.",
            doneText = "Башня пуста? Отлично. Вот плата и уважение пустоши.",
            task = "poi", poiKind = "watchtower", target = 1, rewardGold = 120
        },
        new QuestDef
        {
            id = "use_oasis", giver = "citizen", title = "Живая вода",
            greeting = "Говорят, есть оазис с целебной водой. Искупайся там — и будешь цел.",
            offerText = "Воспользуйся оазисом (вылечись по F) — получишь 60 золота и бинт.",
            doneText = "Вода помогла? Вот награда.",
            task = "poi", poiKind = "oasis", target = 1, rewardGold = 60, rewardItem = "бинт"
        },
        new QuestDef
        {
            id = "kill_chieftain", giver = "trader", title = "Вожак под замком",
            greeting = "Лагерь 3-го тира стал слишком нагл: их вожак грабит караваны.",
            offerText = "Убей главаря лагеря 3-го тира — заплачу 200 золота и +6 репутации Нейтралов.",
            doneText = "Вожак пал? Пустошь дышит спокойнее. Вот плата.",
            task = "chief", target = 1, rewardGold = 200
        },
        new QuestDef
        {
            id = "free_prisoners", giver = "trader", title = "Цепи долой",
            greeting = "В лагерях 2+ тира есть клетки с пленными. Освободи их — пустошь запомнит.",
            offerText = "Освободи пленников из клетки в лагере (F у клетки) — заплачу 150 золота и +4 репутации Нейтралов.",
            doneText = "Цепи долой? Вот плата и уважение пустоши.",
            task = "prisoner", target = 1, rewardGold = 150
        },
    };
}
