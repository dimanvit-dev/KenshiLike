using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Система квестов в стиле Kenshi: нейтральные NPC (торговцы) дают задания.
/// Типы: убить N бандитов, собрать N предметов, доставить в точку.
/// Журнал — клавиша J. Награды: золото + предметы.
/// </summary>
public class QuestSystem : MonoBehaviour
{
    private static QuestSystem _instance;
    public static QuestSystem Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("QuestSystem");
                _instance = go.AddComponent<QuestSystem>();
            }
            return _instance;
        }
    }

    private readonly List<Quest> _activeQuests = new List<Quest>();
    private readonly List<Quest> _completedQuests = new List<Quest>();
    private readonly Dictionary<string, int> _chainStage = new Dictionary<string, int>();
    private bool _showQuestLog;

    [System.Serializable]
    public class Quest
    {
        public string id;
        public string title;
        public string description;
        public QuestType type;
        public string tag = "";   // "bandit"/"wolf" — какой враг считается
        public int target;
        public int progress;
        public bool completed;
        public int rewardGold;
        public string rewardItem;
        public Vector3 targetPos;          // N-3: точка доставки (письмо в лагерь)
        public string targetFaction = ""; // N-3: фракция для зачистки
    }

    public enum QuestType { KillEnemies, CollectItems, Delivery, POIService }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    // ---------------- Публичный API ----------------

    public void StartQuest(string id, string title, string description, QuestType type, int target, int rewardGold = 0, string rewardItem = "", string tag = "")
    {
        foreach (var q in _activeQuests)
            if (q.id == id) return;

        _activeQuests.Add(new Quest
        {
            id = id,
            title = title,
            description = description,
            type = type,
            tag = tag,
            target = target,
            progress = 0,
            completed = false,
            rewardGold = rewardGold,
            rewardItem = rewardItem
        });
        ControlsHint.Notice($"Новый квест: {title} (J — журнал)");
    }

    /// <summary>Убит враг: тег — id фракции бандита или "wolf". Продвигает зачистки/охоты.</summary>
    public void NotifyEnemyKilled(int lvl, string tag = "bandit")
    {
        // T-014: прогресс контрактов (охота/зачистка)
        Contracts.NotifyKill(tag);

        bool wolf = tag == "wolf";
        foreach (var quest in _activeQuests)
        {
            if (quest.completed || quest.type != QuestType.KillEnemies) continue;
            // N-3: тег квеста "bandit" — любая зачистка бандитов; иначе точное совпадение (фракция)
            if (quest.tag == "bandit" && wolf) continue;
            if (quest.tag == "wolf" && !wolf) continue;
            if (!string.IsNullOrEmpty(quest.tag) && quest.tag != "bandit" && quest.tag != "wolf" && quest.tag != tag) continue;
            quest.progress++;
            if (quest.progress >= quest.target) CompleteQuest(quest);
            else ControlsHint.Notice($"Квест: {quest.title} ({quest.progress}/{quest.target})");
        }
    }

    /// <summary>Игрок подобрал/купил предмет: продвигает квесты на сбор (tag = конкретный предмет).</summary>
    public void NotifyItemCollected(string item)
    {
        foreach (var quest in _activeQuests)
        {
            if (quest.completed || quest.type != QuestType.CollectItems) continue;
            if (!string.IsNullOrEmpty(quest.tag) && quest.tag != item) continue;
            quest.progress++;
            if (quest.progress >= quest.target) CompleteQuest(quest);
            else ControlsHint.Notice($"Квест: {quest.title} ({quest.progress}/{quest.target})");
        }
    }

    /// <summary>B-29: игрок выполнил действие с POI (зачистил башню, воспользовался оазисом): продвигает квесты на POI.</summary>
    public void NotifyPOICompleted(string poiKind)
    {
        foreach (var quest in _activeQuests)
        {
            if (quest.completed || quest.type != QuestType.POIService) continue;
            if (!string.IsNullOrEmpty(quest.tag) && quest.tag != poiKind) continue;
            quest.progress++;
            Debug.Log($"[Quest] прогресс poi: {quest.title} ({quest.progress}/{quest.target}), тип={poiKind}");
            if (quest.progress >= quest.target) CompleteQuest(quest);
            else ControlsHint.Notice($"Квест: {quest.title} ({quest.progress}/{quest.target})");
        }
    }

    /// <summary>B-2: поручение на конкретный предмет («найди копьё», «принеси шкуры»).</summary>
    public void OfferCollectQuest(string itemId, string itemName, int target, int gold)
    {
        if (_activeQuests.Count >= 4)
        {
            ControlsHint.Notice("Слишком много незавершённых поручений");
            return;
        }
        StartQuest($"collect_item:{itemId}",
            $"Заказ: {itemName}",
            $"Найти/купить {target} шт. — {itemName}",
            QuestType.CollectItems, target, gold, "", itemName);
    }

    public List<Quest> GetActiveQuests() => _activeQuests;
    public List<Quest> GetCompletedQuests() => _completedQuests;
    public int ActiveCount => _activeQuests.Count;

    /// <summary>
    /// Цепочка поручений в духе Kenshi: stages нарастают (6→8→10→... бандитов),
    /// награды растут; этап хранится в _chainStage и сохраняется (F5/F9).
    /// chainId: "bandit_hunt" | "wolf_hunt" | "supply_run".
    /// </summary>
    public void OfferChainQuest(string chainId)
    {
        int done;
        _chainStage.TryGetValue(chainId, out done);
        int stage = done + 1;
        string tag = "";
        QuestType type = QuestType.KillEnemies;
        string title, desc;
        int target, gold;

        switch (chainId)
        {
            case "bandit_hunt":
                target = Mathf.Min(4 + stage * 2, 16);
                gold = 80 + stage * 45 + GameProgress.PlayerLevel * 10;
                title = $"Зачистка: бандиты ({stage})";
                desc = $"Уничтожить {target} бандитов — с каждым эта платят больше";
                tag = "bandit";
                break;
            case "wolf_hunt":
                target = Mathf.Min(2 + stage, 10);
                gold = 60 + stage * 35;
                title = $"Охота: волки ({stage})";
                desc = $"Уничтожить {target} волков — они гоняют караваны";
                tag = "wolf";
                break;
            default: // supply_run
                type = QuestType.CollectItems;
                target = Mathf.Min(4 + stage * 2, 20);
                gold = 50 + stage * 30;
                title = $"Снабжение ({stage})";
                desc = $"Собрать {target} единиц припасов (шкуры, оружие, зелья)";
                break;
        }

        StartQuest($"chain:{chainId}:{stage}", title, desc, type, target, gold, "", tag);
    }

    /// <summary>Сколько этапов цепочки уже выполнено (для кнопки торговца).</summary>
    public int GetChainStage(string chainId)
    {
        int v;
        _chainStage.TryGetValue(chainId, out v);
        return v;
    }

    /// <summary>Этапы цепочек для сохранения.</summary>
    public List<SaveEntry> GetChainStages()
    {
        var list = new List<SaveEntry>();
        foreach (var kv in _chainStage)
            list.Add(new SaveEntry { key = kv.Key, value = kv.Value });
        return list;
    }

    public void LoadChainStages(List<SaveEntry> entries)
    {
        if (entries == null) return;
        foreach (var e in entries)
            if (!string.IsNullOrEmpty(e.key)) _chainStage[e.key] = e.value;
    }

    /// <summary>N-3: разовое поручение «отнеси письмо в лагерь X»: завершается по факту доставки.</summary>
    public void OfferDeliveryQuest(Vector3 campPos, string campName, int gold, string rewardItem = "")
    {
        string id = "delivery:" + campName;
        if (IsCompletedOnce(id)) return;
        if (_activeQuests.Count >= 4) { ControlsHint.Notice("Слишком много незавершённых поручений"); return; }
        var q = MakeQuest(id, $"Письмо в лагерь: {campName}", $"Отнести письмо в лагерь ({campName}) — подойти вплотную", QuestType.Delivery, 1, gold, rewardItem);
        q.targetPos = campPos;
        _activeQuests.Add(q);
        ControlsHint.Notice($"Новый квест: Письмо в лагерь {campName} (J — журнал)");
    }

    /// <summary>N-3: разовая зачистка «убей N бандитов фракции Y».</summary>
    public void OfferSweepQuest(string factionId, string factionName, int target, int gold)
    {
        string id = "sweep:" + factionId;
        if (IsCompletedOnce(id)) return;
        if (_activeQuests.Count >= 4) { ControlsHint.Notice("Слишком много незавершённых поручений"); return; }
        var q = MakeQuest(id, $"Зачистка: {factionName}", $"Уничтожить {target} бандитов фракции {factionName}", QuestType.KillEnemies, target, gold, "");
        q.tag = factionId;          // матчинг убийств по фракции
        q.targetFaction = factionId;
        _activeQuests.Add(q);
        ControlsHint.Notice($"Новый квест: Зачистка {factionName} (J — журнал)");
    }

    private Quest MakeQuest(string id, string title, string desc, QuestType type, int target, int gold, string rewardItem)
    {
        return new Quest
        {
            id = id, title = title, description = desc, type = type, tag = "",
            target = target, progress = 0, completed = false, rewardGold = gold, rewardItem = rewardItem
        };
    }

    private bool IsCompletedOnce(string id)
    {
        foreach (var q in _completedQuests)
            if (q.id == id) { ControlsHint.Notice("Это поручение уже выполнено"); return true; }
        return false;
    }

    private Transform _playerQuest;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.J)) _showQuestLog = !_showQuestLog;

        // N-3: доставка письма завершается по факту proximity к лагерю
        if (_activeQuests.Count == 0) return;
        if (_playerQuest == null)
        {
            var p = GameObject.Find("Player");
            if (p != null) _playerQuest = p.transform;
            if (_playerQuest == null) return;
        }
        for (int i = _activeQuests.Count - 1; i >= 0; i--)
        {
            var q = _activeQuests[i];
            if (q.type != QuestType.Delivery) continue;
            Vector3 d = q.targetPos - _playerQuest.position;
            d.y = 0f;
            if (d.magnitude < 14f) CompleteQuest(q);
        }
    }

    /// <summary>Торговец предлагает случайную работу (вызывается из меню торговца).</summary>
    public void OfferRandomQuest()
    {
        // Не более 3 активных поручений
        if (_activeQuests.Count >= 3)
        {
            ControlsHint.Notice("Слишком много незавершённых поручений");
            return;
        }

        int roll = Random.Range(0, 3);
        int lvl = GameProgress.PlayerLevel;
        if (roll == 0)
        {
            int target = Random.Range(3, 6);
            int gold = 60 + target * 25 + lvl * 10;
            StartQuest($"kill_{System.DateTime.UtcNow.Ticks}",
                "Зачистка от бандитов",
                $"Уничтожить {target} бандитов в пустоши",
                QuestType.KillEnemies, target, gold, "", "bandit");
        }
        else if (roll == 1)
        {
            int target = Random.Range(3, 8);
            int gold = 40 + target * 15;
            StartQuest($"collect_{System.DateTime.UtcNow.Ticks}",
                "Сбор припасов",
                $"Собрать {target} единиц припасов (шкуры, оружие, зелья)",
                QuestType.CollectItems, target, gold, "");
        }
        else
        {
            int target = Random.Range(2, 4);
            int gold = 80 + target * 30;
            StartQuest($"hunt_{System.DateTime.UtcNow.Ticks}",
                "Охота на волков",
                $"Уничтожить {target} волков — они гоняют караваны",
                QuestType.KillEnemies, target, gold, "шкура волка", "wolf");
        }
    }

    private void CompleteQuest(Quest quest)
    {
        quest.completed = true;
        _activeQuests.Remove(quest);
        _completedQuests.Add(quest);

        // Цепочки поручений: повышаем этап — следующий станет доступен у торговца
        if (quest.id.StartsWith("chain:"))
        {
            string[] parts = quest.id.Split(':'); // chain:<id>:<stage>
            if (parts.Length == 3)
            {
                int cur;
                _chainStage.TryGetValue(parts[1], out cur);
                _chainStage[parts[1]] = Mathf.Max(cur, int.Parse(parts[2]));
            }
        }

        if (quest.rewardGold > 0)
        {
            Inventory.Add("золото", quest.rewardGold);
            ControlsHint.Notice($"Квест выполнен: {quest.title} (+{quest.rewardGold} золота)");
        }
        if (!string.IsNullOrEmpty(quest.rewardItem))
            Inventory.Add(quest.rewardItem);
        Reputation.Add(Faction.Neutral, 3); // выполненное поручение — +репутация Нейтралов

        GameAudio.PlayAt(PlayerPosition(), GameAudio.Thud, 0.5f, 1.3f);
    }

    private static Vector3 PlayerPosition()
    {
        var p = GameObject.Find("Player");
        return p != null ? p.transform.position : Vector3.zero;
    }

    // ---------------- UI ----------------

    private void OnGUI()
    {
        if (!_showQuestLog) return;

        var titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 20, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        var itemStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        itemStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f);

        float pw = 420f;
        float ph = Mathf.Min(120f + (_activeQuests.Count + _completedQuests.Count) * 46f, Screen.height - 120f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);

        var dim = new GUIStyle();
        dim.normal.background = MakeTex(1, 1, new Color(0f, 0f, 0f, 0.72f));
        GUI.Box(panel, "", dim);

        GUI.Label(new Rect(panel.x, panel.y + 10f, pw, 30f), "Журнал квестов (J — закрыть)", titleStyle);

        float y = panel.y + 48f;
        if (_activeQuests.Count == 0 && _completedQuests.Count == 0)
        {
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 26f), "Поручений нет. Спросите торговца о работе.", itemStyle);
            return;
        }

        foreach (var q in _activeQuests)
        {
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 24f), $"• {q.title} ({q.progress}/{q.target})", itemStyle);
            y += 22f;
            GUI.Label(new Rect(panel.x + 30f, y, pw - 48f, 22f), q.description + $" — награда: {q.rewardGold} зол.", itemStyle);
            y += 30f;
        }
        if (_completedQuests.Count > 0)
        {
            y += 6f;
            GUI.Label(new Rect(panel.x + 18f, y, pw - 36f, 24f), $"Выполнено: {_completedQuests.Count}", itemStyle);
        }
    }

    private static Texture2D MakeTex(int w, int h, Color col)
    {
        var tex = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = col;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}