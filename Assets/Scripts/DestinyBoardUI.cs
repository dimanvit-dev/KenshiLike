using UnityEngine;

/// <summary>
/// T-306 (HA01): экран Destiny Board (F4) — ветки мастерства, ранги, прогресс,
/// список узлов с требованиями и бонусами, открытие узлов кнопкой.
/// </summary>
public class DestinyBoardUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private string _selectedId = "sword_1";
    private string _message = "";
    private Vector2 _scroll;
    private GUIStyle _title, _label, _small, _button, _node, _nodeOpen, _nodeAvail, _nodeLocked, _panel, _dim, _barBg, _barFill;

    public static void Close()
    {
        IsOpen = false;
    }

    private void Update()
    {
        if (MainMenu.IsOpen || ControlsHint.IsGameOver) { IsOpen = false; return; }

        if (Input.GetKeyDown(KeyCode.F4))
        {
            IsOpen = !IsOpen;
            GameAudio.Play2D(IsOpen ? GameAudio.UiOpen : GameAudio.UiClose, 0.3f, 1f);
            if (IsOpen) _message = "";
        }

        // Пока экран открыт, герой не ходит/не бьёт (см. PlayerController/SwordCombat).
        if (IsOpen && this != null) Time.timeScale = ControlsHint.IsGameOver ? 0f : 1f;
    }

    private void EnsureStyles()
    {
        if (_title != null) return;
        _title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _title.normal.textColor = new Color(1f, 0.88f, 0.55f);
        _label = new GUIStyle(GUI.skin.label) { fontSize = 14 };
        _label.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
        _small = new GUIStyle(GUI.skin.label) { fontSize = 12 };
        _small.normal.textColor = new Color(0.72f, 0.76f, 0.82f);
        _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        _node = new GUIStyle(GUI.skin.button) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
        _nodeOpen = new GUIStyle(_node);
        _nodeOpen.normal.textColor = new Color(0.65f, 1f, 0.72f);
        _nodeAvail = new GUIStyle(_node);
        _nodeAvail.normal.textColor = new Color(1f, 0.86f, 0.40f);
        _nodeLocked = new GUIStyle(_node);
        _nodeLocked.normal.textColor = new Color(0.6f, 0.63f, 0.68f);
        _panel = new GUIStyle();
        _panel.normal.background = MakeTex(new Color(0.06f, 0.07f, 0.09f, 0.93f));
        _dim = new GUIStyle();
        _dim.normal.background = MakeTex(new Color(0f, 0f, 0f, 0.55f));
        _barBg = new GUIStyle();
        _barBg.normal.background = MakeTex(new Color(0.18f, 0.20f, 0.24f, 0.9f));
        _barFill = new GUIStyle();
        _barFill.normal.background = MakeTex(new Color(0.85f, 0.65f, 0.25f, 0.95f));
    }

    private static Texture2D MakeTex(Color c)
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }

    private void OnGUI()
    {
        if (!IsOpen) return;
        EnsureStyles();

        float pw = Mathf.Min(980f, Screen.width - 40f);
        float ph = Mathf.Min(760f, Screen.height - 40f);
        var panel = new Rect(Screen.width * 0.5f - pw * 0.5f, Screen.height * 0.5f - ph * 0.5f, pw, ph);
        GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), "", _dim);
        GUI.Box(panel, "", _panel);

        GUI.Label(new Rect(panel.x + 10f, panel.y + 10f, pw - 20f, 34f), "DESTINY BOARD — герой = то, что носит", _title);
        GUI.Label(new Rect(panel.x + 14f, panel.y + 44f, pw - 28f, 22f),
            "F4 / ESC — закрыть · уровень ветки растёт от боёв, крафта и ношения снаряжения · узлы открываются вручную", _small);

        float listTop = panel.y + 72f;
        float detailsH = 142f;
        float listH = ph - 72f - detailsH - 14f;
        float contentW = pw - 36f;
        float y = 0f;

        GUI.BeginScrollView(new Rect(panel.x + 10f, listTop, pw - 20f, listH), _scroll, new Rect(0f, 0f, contentW, 12f * 30f));
        string lastCat = "";
        foreach (var b in DestinyBoard.Branches)
        {
            if (b.Category != lastCat)
            {
                lastCat = b.Category;
                GUI.Label(new Rect(6f, y, contentW, 22f), "— " + b.Category + " —", _label);
                y += 24f;
            }
            int lvl = DestinyBoard.MasteryLevel(b.Id);
            float prog = DestinyBoard.MasteryProgress(b.Id);
            GUI.Label(new Rect(10f, y, 250f, 22f), $"{b.Name} · {DestinyBoard.MasteryRank(b.Id)} (ур. {lvl}/20)", _label);
            GUI.Box(new Rect(266f, y + 5f, 130f, 10f), "", _barBg);
            GUI.Box(new Rect(266f, y + 5f, 130f * prog, 10f), "", _barFill);
            for (int tier = 1; tier <= 5; tier++)
            {
                string id = b.Id + "_" + tier;
                bool unlocked = DestinyBoard.IsUnlocked(id);
                bool avail = false;
                if (!unlocked)
                {
                    var nd = DestinyBoard.GetNode(id);
                    bool prevOk = nd != null && (string.IsNullOrEmpty(nd.Requires) || DestinyBoard.IsUnlocked(nd.Requires));
                    avail = prevOk && lvl >= nd.RequiredLevel;
                }
                string mark = unlocked ? "✓ T" + tier : (avail ? "T" + tier : "· T" + tier);
                if (GUI.Button(new Rect(410f + (tier - 1) * 86f, y, 80f, 22f), mark,
                        unlocked ? _nodeOpen : (avail ? _nodeAvail : _nodeLocked)))
                    _selectedId = id;
            }
            y += 28f;
        }
        GUI.EndScrollView();

        // Детали выбранного узла
        var sel = DestinyBoard.GetNode(_selectedId);
        float dy = listTop + listH + 6f;
        GUI.Box(new Rect(panel.x + 12f, dy, pw - 24f, detailsH - 6f), "", _panel);
        if (sel != null)
        {
            bool unlocked = DestinyBoard.IsUnlocked(sel.Id);
            int lvl = DestinyBoard.MasteryLevel(sel.Branch);
            GUI.Label(new Rect(panel.x + 24f, dy + 8f, pw - 48f, 24f),
                $"{sel.Title}  ·  {DestinyBoard.CategoryOf(sel.Branch)} / {DestinyBoard.BranchName(sel.Branch)}", _label);
            GUI.Label(new Rect(panel.x + 24f, dy + 34f, pw - 48f, 20f), "Бонус: " + sel.Bonus, _small);
            GUI.Label(new Rect(panel.x + 24f, dy + 54f, pw - 48f, 20f),
                $"Требование: уровень мастерства {sel.RequiredLevel} (сейчас {lvl})" +
                (string.IsNullOrEmpty(sel.Requires) ? " · предыдущий узел не нужен" : $" · сначала «{sel.Requires}»"), _small);
            string status = unlocked ? "Узел открыт" : "Узел закрыт";
            GUI.Label(new Rect(panel.x + 24f, dy + 76f, 300f, 22f), status, _label);
            if (!unlocked)
            {
                if (GUI.Button(new Rect(panel.x + pw - 190f, dy + 70f, 166f, 28f), "Открыть узел", _button))
                {
                    string reason;
                    _message = DestinyBoard.TryUnlock(sel.Id, out reason) ? "Узел открыт!" : "Нельзя: " + reason;
                }
            }
            if (!string.IsNullOrEmpty(_message))
                GUI.Label(new Rect(panel.x + 300f, dy + 76f, pw - 510f, 22f), _message, _small);
        }

        if (GUI.Button(new Rect(panel.x + pw - 156f, panel.yMax - 36f, 140f, 28f), "Закрыть (F4)", _button))
            IsOpen = false;
    }
}
