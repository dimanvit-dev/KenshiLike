using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// T-014: Контракты с дедлайнами (Battle Brothers / Kenshi).
/// Доска контрактов у городов/торговцев (клавиша L в 40 м от города или торговца):
/// три типа — охота (убить N бандитов/волков), зачистка (убить N бойцов фракции),
/// эскорт (доставка в город). У каждого контракта есть срок (в сутках) и награда.
/// Провал (дедлайн истёк или цель уничтожена) — −репутация Нейтралов.
/// Дедлайн хранится в реальных секундах (Time.time), 1 сутки = 600 с.
/// </summary>
public static class Contracts
{
    public enum Kind { Hunt, Sweep, Escort }

    public class Contract
    {
        public string id;
        public Kind kind;
        public string title;
        public string description;
        public int target;          // сколько убить/доставить
        public int progress;        // текущий прогресс
        public int deadline;        // срок в сутках ( DayNightCycle.DayCount )
        public int rewardGold;
        public string tag = "";     // для охоты: "bandit"/"wolf"; для зачистки: id фракции
        public string factionId = "";// для зачистки
        public string cityName = ""; // для эскорта: город назначения
        public int startDay;        // день взятия (для дедлайна)
        public bool failed;
    }

    private static readonly List<Contract> _active = new List<Contract>();
    private static int _counter;
    private static bool _showBoard;
    private static readonly List<Contract> _boardOffers = new List<Contract>();

    public static IReadOnlyList<Contract> Active => _active;
    public static IReadOnlyList<Contract> BoardOffers => _boardOffers;
    public static int ActiveCount => _active.Count;
    public static int FailedCount { get; private set; }
    public static int CompletedCount { get; private set; }
    public static bool BoardOpen => _showBoard;

    /// <summary>Открыть/закрыть доску контрактов (L). Работает в 40 м от города или торговца.</summary>
    public static void ToggleBoard()
    {
        _showBoard = !_showBoard;
        if (_showBoard) RefreshBoard();
    }

    /// <summary>Можно ли сейчас открыть доску: герой в 40 м от города или торговца.</summary>
    public static bool CanOpenBoard()
    {
        var player = GameObject.Find("Player");
        if (player == null) return false;
        Vector3 pp = player.transform.position;
        foreach (var c in Cities.All)
            if (FlatDist(pp, c.Center) <= c.Radius + 40f) return true;
        // торговец
        foreach (var t in Object.FindObjectsOfType<Trader>())
            if (t != null && FlatDist(pp, t.transform.position) <= 40f) return true;
        return false;
    }

    /// <summary>Сгенерировать предложения для доски: 1 охота, 1 зачистка, 1 эскорт.</summary>
    private static void RefreshBoard()
    {
        _boardOffers.Clear();
        int lvl = GameProgress.PlayerLevel;
        int day = DayNightCycle.DayCount;

        // Охота: убить N бандитов или волков
        {
            bool wolves = Random.value < 0.5f;
            int target = wolves ? Random.Range(2, 5) : Random.Range(3, 7);
            int gold = (wolves ? 50 : 70) + target * 20 + lvl * 8;
            var c = new Contract
            {
                id = $"contract_hunt_{++_counter}",
                kind = Kind.Hunt,
                title = wolves ? "Охота: волки" : "Охота: бандиты",
                description = "",
                target = target,
                deadline = day + Random.Range(2, 5),
                rewardGold = gold,
                tag = wolves ? "wolf" : "bandit",
                startDay = day
            };
            c.description = $"Убить {target} {(wolves ? "волков" : "бандитов")} — награда {gold} золота, срок {c.deadline - day + 1} сут.";
            _boardOffers.Add(c);
        }

        // Зачистка: убить N бойцов конкретной фракции
        {
            Faction f = RandomFaction();
            int target = Random.Range(4, 9);
            int gold = 90 + target * 22 + lvl * 10;
            var c = new Contract
            {
                id = $"contract_sweep_{++_counter}",
                kind = Kind.Sweep,
                title = $"Зачистка: {Factions.Russian(f)}",
                description = "",
                target = target,
                deadline = day + Random.Range(3, 6),
                rewardGold = gold,
                tag = f.ToString(),
                factionId = f.ToString(),
                startDay = day
            };
            c.description = $"Уничтожить {target} бойцов фракции {Factions.Russian(f)} — награда {gold} золота, срок {c.deadline - day + 1} сут.";
            _boardOffers.Add(c);
        }

        // Эскорт: доставить в город
        {
            var cities = Cities.All;
            string cityName = cities.Count > 0 ? cities[Random.Range(0, cities.Count)].Name : "Каменный Брод";
            int gold = 80 + Random.Range(0, 60) + lvl * 8;
            var c = new Contract
            {
                id = $"contract_escort_{++_counter}",
                kind = Kind.Escort,
                title = $"Эскорт: {cityName}",
                description = "",
                target = 1,
                deadline = day + Random.Range(1, 4),
                rewardGold = gold,
                cityName = cityName,
                startDay = day
            };
            c.description = $"Сопроводить караван в {cityName} — награда {gold} золота, срок {c.deadline - day + 1} сут.";
            _boardOffers.Add(c);
        }
    }

    private static Faction RandomFaction()
    {
        var factions = new[] { Faction.Dustmen, Faction.Shek, Faction.Hivers };
        return factions[Random.Range(0, factions.Length)];
    }

    /// <summary>Взять контракт с доски (индекс 0..2). Возвращает false, если уже взят или превышен лимит.</summary>
    public static bool Accept(int boardIndex)
    {
        if (boardIndex < 0 || boardIndex >= _boardOffers.Count) return false;
        if (_active.Count >= 4)
        {
            ControlsHint.Notice("Слишком много активных контрактов (макс. 4)");
            return false;
        }
        var offer = _boardOffers[boardIndex];
        // не дублировать по id
        foreach (var a in _active) if (a.id == offer.id) return false;
        _active.Add(offer);
        _boardOffers.RemoveAt(boardIndex);
        ControlsHint.Notice($"Контракт взят: {offer.title} (срок до {offer.deadline} суток)");
        Debug.Log($"[T-014] контракт взят: {offer.title}, срок {offer.deadline} сут., награда {offer.rewardGold}");
        return true;
    }

    /// <summary>Тик: проверка дедлайнов и прогресса. Вызывается из QuestSystem.Update или отдельно.</summary>
    public static void Tick()
    {
        int day = DayNightCycle.DayCount;
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var c = _active[i];
            // дедлайн истёк?
            if (day > c.deadline && !c.failed)
            {
                FailContract(c, "срок истёк");
                _active.RemoveAt(i);
                continue;
            }
            // эскорт: игрок достиг города назначения? (требует близости игрока, а не просто существования города)
            if (c.kind == Kind.Escort && !string.IsNullOrEmpty(c.cityName))
            {
                var player = GameObject.Find("Player");
                if (player != null)
                {
                    Vector3 pp = player.transform.position;
                    foreach (var city in Cities.All)
                        if (city.Name == c.cityName)
                        {
                            if (FlatDist(pp, city.Center) <= city.Radius + 10f)
                            {
                                CompleteContract(c);
                                _active.RemoveAt(i);
                            }
                            break;
                        }
                }
            }
        }
    }

    /// <summary>Прогресс охоты/зачистки: вызывается из QuestSystem.NotifyEnemyKilled или Bandit.Die.</summary>
    public static void NotifyKill(string tag)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var c = _active[i];
            if (c.failed) continue;
            bool match = false;
            if (c.kind == Kind.Hunt)
            {
                // охота на бандитов (tag="bandit") матчит любой тег фракции бандита;
                // охота на волков (tag="wolf") матчит только "wolf"
                if (c.tag == "bandit") match = IsBanditTag(tag);
                else match = (c.tag == tag);
            }
            else if (c.kind == Kind.Sweep) match = (c.factionId == tag || c.tag == tag);
            if (!match) continue;

            c.progress++;
            Debug.Log($"[T-014] прогресс контракта {c.title}: {c.progress}/{c.target} (тег={tag})");
            if (c.progress >= c.target)
            {
                CompleteContract(c);
                _active.RemoveAt(i);
            }
            else
            {
                ControlsHint.Notice($"Контракт: {c.title} ({c.progress}/{c.target})");
            }
        }
    }

    /// <summary>Является ли тег тегом бандитской фракции (не "wolf", не пустой)?</summary>
    private static bool IsBanditTag(string tag)
    {
        if (string.IsNullOrEmpty(tag) || tag == "wolf") return false;
        return true; // "Dustmen"/"Shek"/"Hivers" — бандиты
    }

    /// <summary>Суммарный прогресс активных контрактов данного типа/тега (для теста).</summary>
    public static int ProgressOf(Kind kind, string tag)
    {
        int sum = 0;
        foreach (var c in _active)
            if (c.kind == kind && (tag == null || c.tag == tag || c.factionId == tag))
                sum += c.progress;
        return sum;
    }

    /// <summary>Суммарный прогресс всех активных контрактов (для диагностики реальных убийств).</summary>
    public static int TotalProgress()
    {
        int sum = 0;
        foreach (var c in _active) sum += c.progress;
        return sum;
    }

    private static void CompleteContract(Contract c)
    {
        if (c.rewardGold > 0) Inventory.Add("золото", c.rewardGold);
        Reputation.Add(Faction.Neutral, 2); // выполненный контракт — +репутация Нейтралов
        CompletedCount++;
        ControlsHint.Notice($"Контракт выполнен: {c.title} (+{c.rewardGold} золота)");
        Debug.Log($"[T-014] контракт выполнен: {c.title}, +{c.rewardGold} золота");
    }

    private static void FailContract(Contract c, string reason)
    {
        c.failed = true;
        Reputation.Add(Faction.Neutral, -3); // провал контракта — −репутация Нейтралов
        FailedCount++;
        ControlsHint.Notice($"Контракт провален: {c.title} ({reason}). −3 репутации Нейтралов");
        Debug.Log($"[T-014] контракт провален: {c.title} ({reason}), −3 репутации Нейтралов");
    }

    /// <summary>Сохранение/загрузка.</summary>
    public static List<SaveEntry> ToSave()
    {
        var list = new List<SaveEntry>();
        foreach (var c in _active)
            list.Add(new SaveEntry { key = "C:" + c.id, value = c.progress });
        return list;
    }

    public static void Load(List<SaveEntry> entries)
    {
        // контракты не восстанавливаются при загрузке (упрощение: только активные в текущей сессии)
    }

    /// <summary>Новая игра: контракты сброшены.</summary>
    public static void Reset()
    {
        _active.Clear();
        _boardOffers.Clear();
        _counter = 0;
        FailedCount = 0;
        CompletedCount = 0;
        _showBoard = false;
    }

    private static float FlatDist(Vector3 a, Vector3 c)
    {
        float dx = a.x - c.x, dz = a.z - c.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    public static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}

/// <summary>
/// T-014: драйвер доски контрактов — ввод (L), тик дедлайнов и UI доски.
/// Регистрируется на игроке в GameBootstrap (как FactionJournal).
/// </summary>
public class ContractsDriver : MonoBehaviour
{
    private void Update()
    {
        // L — доска контрактов (только в 40 м от города/торговца, не в меню)
        if (Input.GetKeyDown(KeyCode.L) && !MainMenu.IsOpen && !ControlsHint.IsGameOver && Contracts.CanOpenBoard())
            Contracts.ToggleBoard();

        // 1/2/3 — взять контракт с доски
        if (Contracts.BoardOpen && !MainMenu.IsOpen)
        {
            for (int i = 0; i < 3; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    Contracts.Accept(i);
        }

        Contracts.Tick();
    }

    private void OnGUI()
    {
        if (!Contracts.BoardOpen) return;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        var itemStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        itemStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
        var warnStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        warnStyle.normal.textColor = new Color(1f, 0.75f, 0.4f);

        var offers = Contracts.BoardOffers;
        var active = Contracts.Active;
        float pw = 460f;
        float ph = Mathf.Min(160f + (offers.Count + active.Count) * 52f, Screen.height - 100f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        var dim = new GUIStyle();
        dim.normal.background = Contracts.MakeTex(1, 1, new Color(0f, 0f, 0f, 0.78f));
        GUI.Box(panel, "", dim);

        GUI.Label(new Rect(panel.x, panel.y + 10f, pw, 30f), "Доска контрактов (L — закрыть)", titleStyle);

        float y = panel.y + 48f;
        if (offers.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 26f), "Предложений нет — зайдите позже.", itemStyle);
            y += 30f;
        }
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 24f), $"[{i + 1}] {o.title}", itemStyle);
            y += 22f;
            GUI.Label(new Rect(panel.x + 30f, y, pw - 48f, 22f), o.description, itemStyle);
            y += 30f;
        }

        if (active.Count > 0)
        {
            y += 6f;
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 24f), $"Активные контракты: {active.Count}", itemStyle);
            y += 26f;
            int day = DayNightCycle.DayCount;
            foreach (var a in active)
            {
                int left = a.deadline - day + 1;
                var style = left <= 1 ? warnStyle : itemStyle;
                GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 22f), $"• {a.title} ({a.progress}/{a.target}), осталось {left} сут.", style);
                y += 24f;
            }
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 26f, pw, 20f), "1/2/3 — взять контракт, L — закрыть", itemStyle);
    }
}