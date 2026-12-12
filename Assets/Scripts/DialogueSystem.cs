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

        _role = trader ? "trader" : "citizen";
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
            _role == "trader" ? "Торговец" : "Горожанин", _title);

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

        if (lines.Count == 0)
            lines.Add(new Line { Text = "Мне нечего тебе предложить, путник.", Dim = true });

        return lines;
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
