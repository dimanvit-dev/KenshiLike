using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Диалоги с NPC: подойти и нажать E. Окно показывает приветствие, доступные
/// поручения (взять) и активные (прогресс, сдать). Квесты берутся из QuestDatabase,
/// поэтому редактируются инструментом F2 или в quests.json без правки кода.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private Transform _npc;
    private string _role = "citizen";
    private float _scanTimer;

    private GUIStyle _title, _body, _small, _button, _dim;

    private void Update()
    {
        if (MainMenu.IsOpen) { IsOpen = false; return; }
        if (InventoryUI.IsOpen || QuestEditor.IsOpen) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.E))
        {
            if (IsOpen) Close();
            else TryOpen();
        }

        if (IsOpen && _npc != null &&
            Vector3.Distance(transform.position, _npc.position) > 5.5f)
            Close();
    }

    private void TryOpen()
    {
        _npc = FindNearestNpc(3.6f, out bool trader);
        if (_npc == null) return;

        // M28: наставник Школы новичка — особый диалог с прогрессом обучения
        _role = _npc.GetComponent<TutorialMentor>() != null ? "mentor" : (trader ? "trader" : "citizen");
        QuestDatabase.EnsureLoaded();
        IsOpen = true;
    }

    private void Close() => IsOpen = false;

    private Transform FindNearestNpc(float radius, out bool trader)
    {
        Transform best = null;
        float bestDist = radius;
        trader = false;

        // Торговцы живут отдельными объектами без Bandit — их надо искать отдельно
        foreach (var t in FindObjectsOfType<Trader>())
        {
            float d = Vector3.Distance(transform.position, t.transform.position);
            if (d < bestDist) { bestDist = d; best = t.transform; trader = true; }
        }

        foreach (var bandit in FindObjectsOfType<Bandit>())
        {
            if (bandit.IsDead) continue;
            float d = Vector3.Distance(transform.position, bandit.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = bandit.transform;
                trader = bandit.GetComponent<Trader>() != null;
            }
        }
        return best;
    }

    private static bool GiverMatches(string giver, string role) =>
        string.IsNullOrEmpty(giver) || giver == "any" || giver == role;

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        const float pw = 620f;
        var lines = BuildLines();
        float ph = 96f + lines.Count * 26f;
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height - ph - 40f, pw, ph);

        GUI.Box(panel, "", _dim);
        GUI.Label(new Rect(panel.x, panel.y + 8f, pw, 26f),
            _role == "mentor" ? "Наставник" : (_role == "trader" ? "Торговец" : "Горожанин"), _title);

        float y = panel.y + 40f;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.Action != null)
            {
                if (GUI.Button(new Rect(panel.x + 470f, y - 2f, 130f, 24f), line.Button, _button))
                    line.Action();
            }
            GUI.Label(new Rect(panel.x + 18f, y, 450f, 24f), line.Text, line.Dim ? _small : _body);
            y += 26f;
        }

        GUI.Label(new Rect(panel.x, panel.yMax - 24f, pw, 20f), "E — закрыть", _small);
    }

    private struct Line
    {
        public string Text;
        public string Button;
        public System.Action Action;
        public bool Dim;
    }

    private List<Line> BuildLines()
    {
        var lines = new List<Line>();
        string greeting = null;

        // M28: наставник Школы новичка — приветствие, текущие шаги обучения и прогресс
        if (_role == "mentor")
        {
            lines.Add(new Line
            {
                Text = "Наставник: «Это Долина новичка — здесь враги не появляются. Освой азы, а потом иди за её границу».",
                Dim = true
            });
            int shown = 0;
            for (int i = 0; i < (int)TutorialStep.Count && shown < 4; i++)
            {
                var st = (TutorialStep)i;
                if (Tutorial.Has(st)) continue;
                lines.Add(new Line
                {
                    Text = $"• {Tutorial.Title(st)} — {Tutorial.Hint(st)}",
                    Dim = false
                });
                shown++;
            }
            if (shown == 0)
                lines.Add(new Line
                {
                    Text = "Ты прошёл все азы. Ступай за границу долины — там начнётся настоящая пустошь!",
                    Dim = true
                });
            lines.Add(new Line
            {
                Text = $"Пройдено шагов обучения: {Tutorial.DoneCount}/{Tutorial.TotalSteps} (панель слева, F4 — скрыть)",
                Dim = true
            });
            return lines;
        }

        foreach (var def in QuestDatabase.All)
        {
            if (def == null || !GiverMatches(def.giver, _role)) continue;
            if (QuestLog.IsCompleted(def.id)) continue;
            if (greeting == null) greeting = def.greeting;

            if (QuestLog.IsActive(def.id))
            {
                int progress = Mathf.Min(QuestLog.Progress(def), def.target);
                bool done = QuestLog.IsComplete(def);
                string progressText = done
                    ? $"{def.title}: готово — сдайте"
                    : $"{def.title}: {progress}/{def.target}";

                var quest = def;
                lines.Add(new Line
                {
                    Text = progressText,
                    Button = done ? "Сдать" : "",
                    Action = done ? (System.Action)(() => QuestLog.TurnIn(quest)) : null
                });
            }
            else
            {
                var quest = def;
                lines.Add(new Line
                {
                    Text = $"{def.title} — {def.offerText}",
                    Button = "Взять",
                    Action = () => QuestLog.Accept(quest)
                });
            }
        }

        if (greeting != null)
            lines.Insert(0, new Line { Text = greeting, Dim = true });

        // Слухи: за 10 золота NPC ставит метку на интересное место (Agent A)
        if (_npc != null)
            lines.Add(new Line
            {
                Text = "Слухи о пустоши — 10 золота (метка на карте)",
                Button = "Спросить",
                Action = AskRumor
            });

        // T-006: сдача связанного бандита страже/горожанину за награду
        if (TiedBanditTrade.Count > 0)
            lines.Add(new Line
            {
                Text = TiedBanditTrade.DialogueText,
                Button = "Сдать",
                Action = () => TiedBanditTrade.HandIn()
            });

        if (lines.Count == 0)
            lines.Add(new Line { Text = "Мне нечего тебе предложить, путник.", Dim = true });

        return lines;
    }

    /// <summary>
    /// Слух за 10 золота: ближайший лагерь/руины/город/станция становятся меткой на карте.
    /// Метка сразу видна в HUD, на мини-карте и на большой карте (N).
    /// </summary>
    public void AskRumor()
    {
        if (Inventory.Get("золото") < 10)
        {
            ControlsHint.Notice("Нет 10 золота — слухи не бесплатны");
            return;
        }

        Vector3 from = transform.position;
        var candidates = new List<(Vector3 pos, string name)>
        {
            (new Vector3(BiomeMap.RuinsAnchor.x, 0f, BiomeMap.RuinsAnchor.y), "город-призрак на северо-западе")
        };

        foreach (var city in Cities.All)
            candidates.Add((city.Center, $"город {city.Name}"));
        foreach (var camp in BanditCamp.Camps)
            candidates.Add((camp.center, $"лагерь фракции (тир {camp.tier})"));
        foreach (var st in CraftingStation.All)
            if (st != null) candidates.Add((st.transform.position, $"станция «{st.Name}»"));

        // Ищем ближайшее, но не «под носом»: интересно то, что в 40–300 м
        Vector3 best = Vector3.zero;
        string bestName = null;
        float bestScore = float.MaxValue;
        foreach (var c in candidates)
        {
            Vector3 d = c.pos - from;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist < 25f) continue;
            float score = dist > 40f ? dist : dist + 200f;   // слишком близкое — в конец очереди
            if (score < bestScore) { bestScore = score; best = c.pos; bestName = c.name; }
        }

        if (bestName == null)
        {
            // Совсем глушь: слух указывает направление в 120 м
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            best = from + new Vector3(Mathf.Cos(a) * 120f, 0f, Mathf.Sin(a) * 120f);
            bestName = "что-то в пустоши (никто не знает что)";
        }

        Inventory.Remove("золото", 10);
        Waypoint.Set(best);

        // T-028: процедурная история региона — случайная легенда рядом
        string legend = RegionHistory.RandomLegendNear(new Vector2(best.x, best.z), 100f);
        string msg = $"Слух: {bestName}";
        if (!string.IsNullOrEmpty(legend))
            msg += $". Легенда: {legend}";
        ControlsHint.Notice(msg);
        Debug.Log($"[Rumor] {bestName} -> ({best.x:0},{best.z:0}), метка на карте");
    }

    private void EnsureStyles()
    {
        if (_title != null) return;

        _title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        _title.normal.textColor = new Color(1f, 0.85f, 0.5f);

        _body = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        _body.normal.textColor = new Color(0.93f, 0.93f, 0.9f);

        _small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        _small.normal.textColor = new Color(0.78f, 0.78f, 0.72f);

        _button = new GUIStyle(GUI.skin.button) { fontSize = 14 };

        _dim = new GUIStyle();
        _dim.normal.background = MakeTex(new Color(0.06f, 0.05f, 0.04f, 0.9f));
    }

    private static Texture2D MakeTex(Color c)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }
}
